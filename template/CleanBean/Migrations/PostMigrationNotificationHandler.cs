using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Notifications;

namespace CleanBean.Migrations;

/// <summary>
/// Publishes what the package import created. The import leaves the pages
/// and the menu items unpublished, so a freshly installed site would otherwise
/// show nothing.
/// </summary>
public class PostMigrationNotificationHandler : INotificationAsyncHandler<MigrationPlansExecutedNotification>
{
    private const string HomePageAlias = "homePage";

    private readonly IContentService _contentService;
    private readonly ILogger<PostMigrationNotificationHandler> _logger;

    public PostMigrationNotificationHandler(
        IContentService contentService,
        ILogger<PostMigrationNotificationHandler> logger)
    {
        _contentService = contentService;
        _logger = logger;
    }

    public Task HandleAsync(MigrationPlansExecutedNotification notification, CancellationToken cancellationToken)
    {
        // Only straight after the import itself, never on a later upgrade step.
        if (HasImportRun(notification.ExecutedPlans) is false)
        {
            return Task.CompletedTask;
        }

        // The menu items are nodes under Home, so the branch publishes them too.
        IContent? home = _contentService.GetRootContent().FirstOrDefault(x => x.ContentType.Alias == HomePageAlias);
        if (home is null)
        {
            _logger.LogWarning("The installed Home page was not found, so nothing was published");
            return Task.CompletedTask;
        }

        // PublishBranch runs as the super user by default.
        foreach (PublishResult item in _contentService.PublishBranch(home, PublishBranchFilter.All, []))
        {
            _logger.LogInformation("Result of publishing '{NodeName}' = {PublishResult}", item.Content.Name, item.Result.ToString());
        }

        return Task.CompletedTask;
    }

    private static bool HasImportRun(IEnumerable<ExecutedMigrationPlan> executedMigrationPlans)
        => executedMigrationPlans
            .SelectMany(plan => plan.CompletedTransitions)
            .Any(transition => transition.MigrationType == typeof(ImportPackageXmlMigration));
}
