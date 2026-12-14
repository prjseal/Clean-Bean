using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using CleanBean.Core.Composing;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;

namespace CleanBean.Core.Persistence.Migrations;

/// <summary>
/// Runs the café tables' migration plan on every start. Umbraco records how far
/// the plan has got in its key-value table (key "Umbraco.Core.Upgrader.State+CafeTables"),
/// so each step runs once per database.
/// </summary>
public class CafeTablesMigrationComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
        => builder.AddNotificationAsyncHandler<UmbracoApplicationStartingNotification, CafeTablesMigrationHandler>();
}

public class CafeTablesMigrationHandler : INotificationAsyncHandler<UmbracoApplicationStartingNotification>
{
    // Not "CleanBean": that is the name of the package's own import plan.
    public const string PlanName = "CafeTables";

    private const int MaxAttempts = 4;

    private readonly IMigrationPlanExecutor _executor;
    private readonly ICoreScopeProvider _scopeProvider;
    private readonly IKeyValueService _keyValueService;
    private readonly ILogger<CafeTablesMigrationHandler> _logger;

    public CafeTablesMigrationHandler(
        IMigrationPlanExecutor executor,
        ICoreScopeProvider scopeProvider,
        IKeyValueService keyValueService,
        ILogger<CafeTablesMigrationHandler> logger)
    {
        _executor = executor;
        _scopeProvider = scopeProvider;
        _keyValueService = keyValueService;
        _logger = logger;
    }

    public async Task HandleAsync(UmbracoApplicationStartingNotification notification, CancellationToken cancellationToken)
    {
        // Only once Umbraco itself is installed and upgraded.
        if (notification.RuntimeLevel < RuntimeLevel.Run)
        {
            return;
        }

        var plan = new MigrationPlan(PlanName);
        plan.From(string.Empty)
            .To<AddContactSubmissionTable>("cleanbean-contact-submission")
            .To<AddOrderTable>("cleanbean-order")
            .To<AddMessageTable>("cleanbean-message");

        // The upgrader reports a failed step in its result: it does not throw.
        // The plan runs in one transaction that holds the write lock from its
        // first statement (see StartupDatabase.RunAsWriterAsync for why), so
        // Umbraco's own startup writes cannot leave a step with a stale read.
        // If the lock itself is busy for longer than Umbraco's lock timeout,
        // nothing has been written, so the plan is simply tried again.
        var upgrader = new Upgrader(plan);
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            ExecutedMigrationPlan result;
            try
            {
                using ICoreScope scope = _scopeProvider.CreateCoreScope();
                scope.WriteLock(Constants.Locks.KeyValues);
                result = await upgrader.ExecuteAsync(_executor, _scopeProvider, _keyValueService);
                if (result.Successful)
                {
                    scope.Complete();
                }
            }
            catch (Exception ex) when (StartupDatabase.IsLocked(ex) && attempt < MaxAttempts)
            {
                _logger.LogWarning("Café tables migration could not take the database write lock (attempt {Attempt} of {MaxAttempts}); trying again.", attempt, MaxAttempts);
                continue;
            }

            if (result.Successful)
            {
                _logger.LogInformation("Café tables migration: plan '{Plan}' is up to date.", PlanName);
                return;
            }

            if (result.Exception is not null && StartupDatabase.IsLocked(result.Exception) && attempt < MaxAttempts)
            {
                _logger.LogWarning("Café tables migration hit a locked database (attempt {Attempt} of {MaxAttempts}); trying again.", attempt, MaxAttempts);
                continue;
            }

            // Without its tables the site cannot store messages or orders, so
            // stop the start: the next start runs the remaining steps.
            throw new InvalidOperationException(
                $"The '{PlanName}' migration plan failed at state '{result.FinalState}'.", result.Exception);
        }
    }
}
