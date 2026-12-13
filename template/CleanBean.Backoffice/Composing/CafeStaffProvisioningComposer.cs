using CleanBean.Core;
using CleanBean.Core.Composing;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.HostedServices;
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
        // Twice: once while the site starts, and again after it has started,
        // for an install where the first pass ran before there was a database.
        builder.AddNotificationAsyncHandler<UmbracoApplicationStartingNotification, CafeStaffProvisioningHandler>();
        builder.AddNotificationAsyncHandler<UmbracoApplicationStartedNotification, CafeStaffProvisioningHandler>();
    }
}

public class CafeStaffProvisioningHandler :
    INotificationAsyncHandler<UmbracoApplicationStartingNotification>,
    INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    private const int MaxAttempts = 6;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    private readonly IRuntimeState _runtimeState;
    private readonly IBackgroundTaskQueue _backgroundTaskQueue;
    private readonly IUserGroupService _userGroupService;
    private readonly IShortStringHelper _shortStringHelper;
    private readonly ILogger<CafeStaffProvisioningHandler> _logger;

    public CafeStaffProvisioningHandler(
        IRuntimeState runtimeState,
        IBackgroundTaskQueue backgroundTaskQueue,
        IUserGroupService userGroupService,
        IShortStringHelper shortStringHelper,
        ILogger<CafeStaffProvisioningHandler> logger)
    {
        _runtimeState = runtimeState;
        _backgroundTaskQueue = backgroundTaskQueue;
        _userGroupService = userGroupService;
        _shortStringHelper = shortStringHelper;
        _logger = logger;
    }

    public Task HandleAsync(UmbracoApplicationStartingNotification notification, CancellationToken cancellationToken)
    {
        if (notification.RuntimeLevel == RuntimeLevel.Run)
        {
            QueueProvisioning();
        }

        return Task.CompletedTask;
    }

    public Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken cancellationToken)
    {
        if (_runtimeState.Level == RuntimeLevel.Run)
        {
            QueueProvisioning();
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// The work goes on Umbraco's background queue instead of running here.
    /// On a first start the search index is filled from that same queue, and
    /// it reads the user tables while it does. Creating a user group at the
    /// same moment can leave the two waiting on each other for ever on
    /// SQLite, with the site never answering. The queue runs one job at a
    /// time, so the two can no longer overlap.
    /// See umbraco-bugs/sqlite-first-boot-deadlock-on-17.md.
    /// </summary>
    private void QueueProvisioning() =>
        _backgroundTaskQueue.QueueBackgroundWorkItem(ProvisionAsync);

    private async Task ProvisionAsync(CancellationToken cancellationToken)
    {
        // The job is idempotent, so a lock error is answered by doing all of
        // it again. A lock error means another connection committed between
        // this one's read and its write, and a new attempt reads afresh.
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
