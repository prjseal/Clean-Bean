using System.Xml.Linq;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentPublishing;
using Umbraco.Cms.Core.Packaging;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Notifications;

namespace CleanBean.Migrations;

/// <summary>
/// Publishes what the package import created. The import leaves the Library
/// elements and the pages unpublished, so a freshly installed site would
/// otherwise show nothing. Then rebuilds the Library elements index, which the
/// import and publish leave empty, so the site search finds menu items.
/// </summary>
public class PostMigrationNotificationHandler : INotificationAsyncHandler<MigrationPlansExecutedNotification>
{
    private const string HomePageAlias = "homePage";

    private readonly IContentService _contentService;
    private readonly IElementService _elementService;
    private readonly IElementPublishingService _elementPublishingService;
    private readonly IDistributedContentIndexRebuilder _indexRebuilder;
    private readonly ILogger<PostMigrationNotificationHandler> _logger;

    public PostMigrationNotificationHandler(
        IContentService contentService,
        IElementService elementService,
        IElementPublishingService elementPublishingService,
        IDistributedContentIndexRebuilder indexRebuilder,
        ILogger<PostMigrationNotificationHandler> logger)
    {
        _contentService = contentService;
        _elementService = elementService;
        _elementPublishingService = elementPublishingService;
        _indexRebuilder = indexRebuilder;
        _logger = logger;
    }

    public async Task HandleAsync(MigrationPlansExecutedNotification notification, CancellationToken cancellationToken)
    {
        // Only straight after the import itself, never on a later upgrade step.
        if (HasImportRun(notification.ExecutedPlans) is false)
        {
            return;
        }

        // The elements first, so the pages that pick them (the menu) can render them.
        await PublishPackageElementsAsync();

        // The menu items are Library elements, which the site search reads from the
        // draft elements index. Nothing in the import adds them to it, so rebuild it.
        if (_indexRebuilder.Rebuild(Constants.Search.IndexAliases.DraftElements) is false)
        {
            _logger.LogWarning("The draft elements index was not rebuilt, so the site search may not find menu items until it is rebuilt in Settings");
        }

        IContent? home = _contentService.GetRootContent().FirstOrDefault(x => x.ContentType.Alias == HomePageAlias);
        if (home is null)
        {
            _logger.LogWarning("The installed Home page was not found, so nothing was published");
            return;
        }

        // PublishBranch runs as the super user by default.
        foreach (PublishResult item in _contentService.PublishBranch(home, PublishBranchFilter.All, []))
        {
            _logger.LogInformation("Result of publishing '{NodeName}' = {PublishResult}", item.Content.Name, item.Result.ToString());
        }
    }

    // Only the package's own elements are touched, and only the ones the
    // package marks as published, so a site's existing elements stay as they are.
    private async Task PublishPackageElementsAsync()
    {
        if (PackageMigrationResource.TryGetEmbeddedPackageDataManifest(typeof(ImportPackageXmlMigration), out var packageXml, out var zipArchive) is false
            || packageXml?.Root is null)
        {
            _logger.LogWarning("Could not read the embedded package to publish its Library elements");
            return;
        }

        zipArchive?.Dispose();

        var elementKeys = packageXml.Root
            .Elements("Elements")
            .Elements("ElementSet")
            .Elements()
            .Where(x => (string?)x.Attribute("isPublished") == "true")
            .Select(x => Guid.TryParse((string?)x.Attribute("key"), out var key) ? key : Guid.Empty)
            .Where(key => key != Guid.Empty)
            .ToList();

        foreach (IElement element in _elementService.GetByIds(elementKeys))
        {
            if (element.Published)
            {
                continue;
            }

            var publishResult = await _elementPublishingService.PublishAsync(
                element.Key,
                [new CulturePublishScheduleModel { Culture = null }],
                Constants.Security.SuperUserKey);

            _logger.LogInformation("Result of publishing element '{ElementName}' = {PublishResult}", element.Name, publishResult.Status);
        }
    }

    private static bool HasImportRun(IEnumerable<ExecutedMigrationPlan> executedMigrationPlans)
        => executedMigrationPlans
            .SelectMany(plan => plan.CompletedTransitions)
            .Any(transition => transition.MigrationType == typeof(ImportPackageXmlMigration));
}
