using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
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

        var upgrader = new Upgrader(plan);
        await upgrader.ExecuteAsync(_executor, _scopeProvider, _keyValueService);
        _logger.LogInformation("Café tables migration: plan '{Plan}' is up to date.", PlanName);
    }
}
