using CleanBean.Core;
using CleanBean.Core.Composing;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;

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
/// ApplicationStarting handler, registered earlier). On Umbraco 19 the site is
/// already answering requests by then, but the front end shows the maintenance
/// page until the Starting handlers have finished, so the member area is still
/// protected before anyone can open it. Then again on UmbracoApplicationStarted,
/// to catch anything the first pass could not do. Both passes run in one
/// transaction that holds the write lock from the start (StartupDatabase), so
/// Umbraco's own startup writes cannot leave it with a stale read.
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

    private readonly IRuntimeState _runtimeState;
    private readonly IMemberGroupService _memberGroupService;
    private readonly IPublicAccessService _publicAccessService;
    private readonly IContentService _contentService;
    private readonly ICoreScopeProvider _scopeProvider;
    private readonly ILogger<MembershipProvisioningHandler> _logger;

    public MembershipProvisioningHandler(
        IRuntimeState runtimeState,
        IMemberGroupService memberGroupService,
        IPublicAccessService publicAccessService,
        IContentService contentService,
        ICoreScopeProvider scopeProvider,
        ILogger<MembershipProvisioningHandler> logger)
    {
        _runtimeState = runtimeState;
        _memberGroupService = memberGroupService;
        _publicAccessService = publicAccessService;
        _contentService = contentService;
        _scopeProvider = scopeProvider;
        _logger = logger;
    }

    public async Task HandleAsync(UmbracoApplicationStartingNotification notification, CancellationToken cancellationToken)
    {
        if (notification.RuntimeLevel != RuntimeLevel.Run)
        {
            return;
        }

        // ProvisionAsync holds the write lock from its first statement, so a
        // lock error here is rare: it means another writer kept the lock past
        // Umbraco's lock timeout. Try again straight away before leaving it
        // to the second pass.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await ProvisionAsync();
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
                await ProvisionAsync();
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

    private const int MaxAttempts = 12;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);

    // One transaction, a writer from the start (see StartupDatabase).
    private Task ProvisionAsync() => StartupDatabase.RunAsWriterAsync(_scopeProvider, async () =>
    {
        await EnsureCustomersGroupAsync();
        await EnsurePublicAccessAsync();
    });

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

            Attempt<PublicAccessEntry?, PublicAccessOperationStatus> created = await _publicAccessService.CreateAsync(entry);
            if (created.Success)
            {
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
    }
}
