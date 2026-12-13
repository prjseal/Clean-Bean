using CleanBean.Core;
using CleanBean.Core.Composing;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Extensions;

namespace CleanBean.Membership.Composing;

/// <summary>
/// Provisions the Customers member group and the Public Access entries gating
/// the member area, idempotently, on every boot. In code because neither
/// uSync's core handlers nor a package import carry member groups or public
/// access rules, so a fresh install would have an open member area.
/// </summary>
/// <remarks>
/// It runs twice. First on UmbracoApplicationStarting, where the pages already
/// exist on a package install (the package import has run) and, in practice,
/// on a template install too (uSync's first boot import is also an
/// ApplicationStarting handler, registered earlier). Nothing else is writing
/// to the database at that point, so the member area is protected before the
/// site takes its first request. Then again on UmbracoApplicationStarted, to
/// catch anything the first pass could not do. By then, on a fresh install on
/// SQLite, the startup rebuild of the search indexes can hold the write lock
/// for about 30 seconds, so that pass retries on a lock error.
///
/// On Umbraco 17.9.0 the package import runs in a background service after the
/// site has started, and both passes run at the same moment once it finishes.
/// So the passes take turns (<see cref="Gate"/>), and a rule that another pass
/// created first counts as done, not as a failure.
/// </remarks>
public class MembershipProvisioningComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.AddNotificationAsyncHandler<UmbracoApplicationStartingNotification, MembershipProvisioningHandler>();
        builder.AddNotificationAsyncHandler<UmbracoApplicationStartedNotification, MembershipProvisioningHandler>();
    }
}

public class MembershipProvisioningHandler :
    INotificationAsyncHandler<UmbracoApplicationStartingNotification>,
    INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    private static readonly (string Name, Guid Key)[] ProtectedPages =
    [
        ("Dashboard", SiteContent.DashboardPage),
        ("Messages", SiteContent.MessagesPage),
        ("Your Usual", SiteContent.UsualOrderPage),
        ("Place Order", SiteContent.PlaceOrderPage),
        ("Member Perks", SiteContent.MemberPerksPage),
    ];

    /// <summary>One provisioning pass at a time, across both notifications.</summary>
    private static readonly SemaphoreSlim Gate = new(1, 1);

    private readonly IRuntimeState _runtimeState;
    private readonly IMemberGroupService _memberGroupService;
    private readonly IPublicAccessService _publicAccessService;
    private readonly IContentService _contentService;
    private readonly AppCaches _appCaches;
    private readonly ILogger<MembershipProvisioningHandler> _logger;

    public MembershipProvisioningHandler(
        IRuntimeState runtimeState,
        IMemberGroupService memberGroupService,
        IPublicAccessService publicAccessService,
        IContentService contentService,
        AppCaches appCaches,
        ILogger<MembershipProvisioningHandler> logger)
    {
        _runtimeState = runtimeState;
        _memberGroupService = memberGroupService;
        _publicAccessService = publicAccessService;
        _contentService = contentService;
        _appCaches = appCaches;
        _logger = logger;
    }

    public async Task HandleAsync(UmbracoApplicationStartingNotification notification, CancellationToken cancellationToken)
    {
        if (notification.RuntimeLevel != RuntimeLevel.Run)
        {
            return;
        }

        // A lock error here means another connection committed between this
        // one's read and its write. A new attempt reads afresh, so try again
        // straight away before leaving it to the second pass.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await ProvisionAsync(cancellationToken);
                return;
            }
            catch (Exception ex) when (StartupDatabase.IsLocked(ex) && attempt < 3)
            {
                _logger.LogWarning("Membership provisioning hit a locked database while the site was starting (attempt {Attempt}); trying again.", attempt);
            }
            catch (Exception ex)
            {
                // Never stop the site starting. The second pass tries again.
                _logger.LogWarning(ex, "Membership provisioning could not finish while the site was starting. It runs again once the site has started.");
                return;
            }
        }
    }

    public async Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken cancellationToken)
    {
        if (_runtimeState.Level != RuntimeLevel.Run)
        {
            _logger.LogInformation(
                "Membership provisioning skipped: runtime level is {Level}, not Run.", _runtimeState.Level);
            return;
        }

        // Both steps are idempotent, so on a lock error retry the whole thing
        // until the lock is free. Never let provisioning take the site down:
        // log and move on.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await ProvisionAsync(cancellationToken);
                return;
            }
            catch (Exception ex) when (StartupDatabase.IsLocked(ex) && attempt < MaxAttempts)
            {
                _logger.LogWarning(
                    "Membership provisioning hit a locked database (attempt {Attempt} of {MaxAttempts}); retrying in {Delay}s.",
                    attempt, MaxAttempts, RetryDelay.TotalSeconds);
                await Task.Delay(RetryDelay, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Membership provisioning failed. The member area's protection may be incomplete.");
                return;
            }
        }
    }

    private async Task ProvisionAsync(CancellationToken cancellationToken)
    {
        await Gate.WaitAsync(cancellationToken);
        try
        {
            await EnsureCustomersGroupAsync();
            await EnsurePublicAccessAsync();
        }
        finally
        {
            Gate.Release();
        }
    }

    private const int MaxAttempts = 12;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);

    private async Task EnsureCustomersGroupAsync()
    {
        IMemberGroup? group = await _memberGroupService.GetByNameAsync(SiteContent.CustomersGroup);
        if (group is not null)
        {
            _logger.LogDebug("Membership provisioning: member group '{Group}' already exists.", group.Name);
            return;
        }

        var created = await _memberGroupService.CreateAsync(new MemberGroup { Name = SiteContent.CustomersGroup });
        if (created.Success)
        {
            _logger.LogInformation("Membership provisioning: created member group '{Group}'.", SiteContent.CustomersGroup);
        }
        else
        {
            _logger.LogError(
                "Membership provisioning: creating member group '{Group}' failed with {Status}.",
                SiteContent.CustomersGroup, created.Status);
        }
    }

    private async Task EnsurePublicAccessAsync()
    {
        // Resolved through IContentService (the database, not the published
        // cache), so this is safe right after a first boot import, before the
        // cache is warm.
        if (_contentService.GetById(SiteContent.LoginPage) is null)
        {
            _logger.LogWarning(
                "Membership provisioning: login page {Key} not found, so the Public Access entries were skipped.",
                SiteContent.LoginPage);
            return;
        }

        // Read the rules from the database, not Umbraco's in-memory list, which
        // on Umbraco 17 can lag behind rules another pass has just created
        // (umbraco-bugs/protected-pages-cache-misses-new-rules-on-17.md).
        _appCaches.IsolatedCaches.ClearCache<PublicAccessEntry>();

        var createdAny = false;
        foreach ((string name, Guid key) in ProtectedPages)
        {
            if (_contentService.GetById(key) is null)
            {
                _logger.LogWarning(
                    "Membership provisioning: protected page '{Name}' ({Key}) not found, skipped.", name, key);
                continue;
            }

            // Treats both a failed attempt and a null entry as "no entry yet".
            var existing = await _publicAccessService.GetEntryByContentKeyWithoutAncestorsAsync(key);
            if (existing.Success && existing.Result is not null)
            {
                _logger.LogDebug("Membership provisioning: '{Name}' is already protected.", name);
                continue;
            }

            var entry = new PublicAccessEntrySlim
            {
                ContentId = key,
                MemberGroupNames = [SiteContent.CustomersGroup],
                LoginPageId = SiteContent.LoginPage,
                ErrorPageId = SiteContent.LoginPage,
            };

            Attempt<PublicAccessEntry?, PublicAccessOperationStatus> created;
            try
            {
                created = await _publicAccessService.CreateAsync(entry);
            }
            catch (Exception ex) when (StartupDatabase.IsDuplicate(ex))
            {
                // Another writer created the rule between the check and the
                // insert. The rule is there, which is the outcome wanted.
                _logger.LogInformation("Membership provisioning: '{Name}' was already protected.", name);
                continue;
            }

            if (created.Success)
            {
                createdAny = true;
                _logger.LogInformation(
                    "Membership provisioning: protected '{Name}' for group '{Group}'.",
                    name, SiteContent.CustomersGroup);
            }
            else
            {
                _logger.LogError(
                    "Membership provisioning: protecting '{Name}' failed with {Status}.", name, created.Status);
            }
        }

        if (createdAny)
        {
            _ = Task.Run(RepairProtectedPagesCacheAsync);
        }
    }

    /// <summary>
    /// Umbraco keeps the list of protected pages in memory. On Umbraco 17, when
    /// the rules are created while the site is taking its first requests, that
    /// list can be left without the newest ones: a request that read the list a
    /// moment earlier stores its older copy over the new one. The rules are in
    /// the database, but the pages stay open to everyone until a restart. So
    /// this looks at the list shortly after creating the rules, and again a
    /// little later, and throws it away if a rule is missing from it.
    /// See umbraco-bugs/protected-pages-cache-misses-new-rules-on-17.md.
    /// </summary>
    private async Task RepairProtectedPagesCacheAsync()
    {
        try
        {
            foreach (int seconds in (int[])[1, 4, 10])
            {
                await Task.Delay(TimeSpan.FromSeconds(seconds));

                var missing = false;
                foreach ((_, Guid key) in ProtectedPages)
                {
                    if (_contentService.GetById(key) is null)
                    {
                        continue;
                    }

                    var entry = await _publicAccessService.GetEntryByContentKeyWithoutAncestorsAsync(key);
                    missing |= entry.Success is false || entry.Result is null;
                }

                if (missing)
                {
                    _appCaches.IsolatedCaches.ClearCache<PublicAccessEntry>();
                    _logger.LogWarning("Membership provisioning: the in-memory list of protected pages was out of date, so it was cleared.");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Membership provisioning: checking the in-memory list of protected pages failed.");
        }
    }
}
