using CleanBean.Core;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Web;

namespace CleanBean.Headless.Revalidate;

public class NextJsRevalidateComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.AddHttpClient(NextJsRevalidateService.HttpClientName);
        builder.Services.AddTransient<NextJsRevalidateService>();
        builder.AddNotificationAsyncHandler<ContentPublishedNotification, NextJsRevalidateNotificationHandler>();
        builder.AddNotificationAsyncHandler<ContentUnpublishedNotification, NextJsRevalidateNotificationHandler>();
        builder.AddNotificationAsyncHandler<ContentMovedToRecycleBinNotification, NextJsRevalidateNotificationHandler>();
        builder.AddNotificationAsyncHandler<ContentDeletedNotification, NextJsRevalidateNotificationHandler>();
        builder.AddNotificationAsyncHandler<ElementPublishedNotification, NextJsRevalidateNotificationHandler>();
        builder.AddNotificationAsyncHandler<DictionaryItemSavedNotification, NextJsRevalidateNotificationHandler>();

        builder.Services.AddOptions<NextJsRevalidateOptions>()
            .BindConfiguration("NextJs:Revalidate")
            .ValidateDataAnnotations();
    }
}

/// <summary>
/// Sends the revalidate messages as content changes. Does nothing unless
/// <c>NextJs:Revalidate:Enabled</c> is true.
/// </summary>
public class NextJsRevalidateNotificationHandler :
    INotificationAsyncHandler<ContentPublishedNotification>,
    INotificationAsyncHandler<ContentUnpublishedNotification>,
    INotificationAsyncHandler<ContentDeletedNotification>,
    INotificationAsyncHandler<ContentMovedToRecycleBinNotification>,
    INotificationAsyncHandler<ElementPublishedNotification>,
    INotificationAsyncHandler<DictionaryItemSavedNotification>
{
    private readonly NextJsRevalidateService _revalidateService;
    private readonly NextJsRevalidateOptions _config;
    private readonly IUmbracoContextAccessor _umbracoContextAccessor;

    public NextJsRevalidateNotificationHandler(
        NextJsRevalidateService revalidateService,
        IOptions<NextJsRevalidateOptions> options,
        IUmbracoContextAccessor umbracoContextAccessor)
    {
        _revalidateService = revalidateService;
        _config = options.Value;
        _umbracoContextAccessor = umbracoContextAccessor;
    }

    public async Task HandleAsync(ContentPublishedNotification notification, CancellationToken cancellationToken)
    {
        if (!_config.Enabled)
        {
            return;
        }

        // Home and its children make up the navigation, and Site Settings
        // (also a child of Home) holds the extra links and the footer.
        if (notification.PublishedEntities.Any(content => content.Level is 1 or 2))
        {
            await _revalidateService.ForNavigation();
        }

        if (notification.PublishedEntities.Any(content => content.ContentType.Alias == SiteContent.Aliases.MenuPage))
        {
            await _revalidateService.ForMenu();
        }

        if (_umbracoContextAccessor.TryGetUmbracoContext(out IUmbracoContext? umbracoContext) && umbracoContext.Content is not null)
        {
            foreach (IContent content in notification.PublishedEntities)
            {
                var path = umbracoContext.Content.GetById(content.Key)?.Url();
                if (!string.IsNullOrEmpty(path) && path != "#")
                {
                    await _revalidateService.ForContent(path);
                }
            }
        }
    }

    public async Task HandleAsync(ContentUnpublishedNotification notification, CancellationToken cancellationToken)
    {
        if (_config.Enabled && notification.UnpublishedEntities.Any())
        {
            await _revalidateService.IsUnpublished();
        }
    }

    public async Task HandleAsync(ContentMovedToRecycleBinNotification notification, CancellationToken cancellationToken)
    {
        if (_config.Enabled && notification.MoveInfoCollection.Any())
        {
            await _revalidateService.IsTrashed();
        }
    }

    public async Task HandleAsync(ContentDeletedNotification notification, CancellationToken cancellationToken)
    {
        if (_config.Enabled && notification.DeletedEntities.Any())
        {
            await _revalidateService.IsDeleted();
        }
    }

    // Menu items are Library elements, so a new price reaches the menu when
    // the element is published, not when a page is.
    public async Task HandleAsync(ElementPublishedNotification notification, CancellationToken cancellationToken)
    {
        if (_config.Enabled && notification.PublishedEntities.Any(element => element.ContentType.Alias == SiteContent.Aliases.MenuItem))
        {
            await _revalidateService.ForMenu();
        }
    }

    public async Task HandleAsync(DictionaryItemSavedNotification notification, CancellationToken cancellationToken)
    {
        if (_config.Enabled && notification.SavedEntities.Any())
        {
            await _revalidateService.ForLocalisation();
        }
    }
}
