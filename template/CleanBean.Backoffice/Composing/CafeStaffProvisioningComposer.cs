using CleanBean.Core;
using CleanBean.Core.Composing;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;

namespace CleanBean.Backoffice.Composing;

/// <summary>
/// Gives the backoffice's Café section (the staff inbox) to the people who
/// should see it, on every boot and idempotently: a "Café staff" user group
/// with the Café section only, plus the section on the Administrators group.
/// In code because neither uSync's core handlers nor a package import carry
/// user groups, so a fresh install would not have them.
///
/// No user is created: the README shows how to add a staff user to the group.
/// </summary>
public class CafeStaffProvisioningComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        // Twice, for the same reason as MembershipProvisioningComposer: once
        // while the site starts, before it takes requests, and again after it
        // has started, when the first pass could not finish.
        builder.AddNotificationAsyncHandler<UmbracoApplicationStartingNotification, CafeStaffProvisioningHandler>();
        builder.AddNotificationAsyncHandler<UmbracoApplicationStartedNotification, CafeStaffProvisioningHandler>();
    }
}

public class CafeStaffProvisioningHandler :
    INotificationAsyncHandler<UmbracoApplicationStartingNotification>,
    INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    private const int MaxAttempts = 12;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);

    private readonly IRuntimeState _runtimeState;
    private readonly IUserGroupService _userGroupService;
    private readonly IShortStringHelper _shortStringHelper;
    private readonly ILogger<CafeStaffProvisioningHandler> _logger;

    public CafeStaffProvisioningHandler(
        IRuntimeState runtimeState,
        IUserGroupService userGroupService,
        IShortStringHelper shortStringHelper,
        ILogger<CafeStaffProvisioningHandler> logger)
    {
        _runtimeState = runtimeState;
        _userGroupService = userGroupService;
        _shortStringHelper = shortStringHelper;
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
                await EnsureStaffGroupAsync();
                await EnsureAdminsHaveSectionAsync();
                return;
            }
            catch (Exception ex) when (StartupDatabase.IsLocked(ex) && attempt < 3)
            {
                _logger.LogWarning("Café staff provisioning hit a locked database while the site was starting (attempt {Attempt}); trying again.", attempt);
            }
            catch (Exception ex)
            {
                // Never stop the site starting. The second pass tries again.
                _logger.LogWarning(ex, "Café staff provisioning could not finish while the site was starting. It runs again once the site has started.");
                return;
            }
        }
    }

    public async Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken cancellationToken)
    {
        if (_runtimeState.Level != RuntimeLevel.Run)
        {
            return;
        }

        // The search index rebuild can hold SQLite's write lock just after a
        // first start, so retry the whole (idempotent) job on a lock error.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await EnsureStaffGroupAsync();
                await EnsureAdminsHaveSectionAsync();
                return;
            }
            catch (Exception ex) when (StartupDatabase.IsLocked(ex) && attempt < MaxAttempts)
            {
                _logger.LogWarning(
                    "Café staff provisioning hit a locked database (attempt {Attempt} of {MaxAttempts}); retrying in {Delay}s.",
                    attempt, MaxAttempts, RetryDelay.TotalSeconds);
                await Task.Delay(RetryDelay, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Café staff provisioning failed. The Café section may not be visible to staff.");
                return;
            }
        }
    }

    private async Task<IUserGroup?> EnsureStaffGroupAsync()
    {
        IUserGroup? group = await _userGroupService.GetAsync(CafeSection.StaffGroupAlias);
        if (group is not null)
        {
            if (!group.AllowedSections.Contains(CafeSection.Alias))
            {
                group.AddAllowedSection(CafeSection.Alias);
                await _userGroupService.UpdateAsync(group, Umbraco.Cms.Core.Constants.Security.SuperUserKey);
            }

            _logger.LogDebug("Café staff provisioning: user group '{Group}' already exists.", group.Name);
            return group;
        }

        var created = new UserGroup(_shortStringHelper)
        {
            Alias = CafeSection.StaffGroupAlias,
            Name = CafeSection.StaffGroupName,
            Description = "Café staff: see orders and reply to member messages in the Café section. No access to content or settings.",
            Icon = "icon-coffee",
            HasAccessToAllLanguages = true,
        };
        created.AddAllowedSection(CafeSection.Alias);

        var result = await _userGroupService.CreateAsync(created, Umbraco.Cms.Core.Constants.Security.SuperUserKey);
        if (!result.Success)
        {
            _logger.LogError("Café staff provisioning: creating user group failed with {Status}.", result.Status);
            return null;
        }

        _logger.LogInformation("Café staff provisioning: created user group '{Group}'.", created.Name);
        return result.Result;
    }

    private async Task EnsureAdminsHaveSectionAsync()
    {
        IUserGroup? admins = await _userGroupService.GetAsync(Umbraco.Cms.Core.Constants.Security.AdminGroupKey);
        if (admins is null || admins.AllowedSections.Contains(CafeSection.Alias))
        {
            return;
        }

        admins.AddAllowedSection(CafeSection.Alias);
        await _userGroupService.UpdateAsync(admins, Umbraco.Cms.Core.Constants.Security.SuperUserKey);
        _logger.LogInformation("Café staff provisioning: gave the Administrators group the Café section.");
    }
}
