using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services.Navigation;

namespace CleanBean.Core.Routing;

/// <summary>
/// Serves the site's Page Not Found page, with a 404 status, when no content
/// matches the requested URL.
/// </summary>
/// <remarks>
/// A package cannot set <c>Umbraco:CMS:Content:Error404Collection</c> in the
/// host site's appsettings.json, so this finder does the same job in code. A
/// page configured there still takes precedence: the configured 404 finder
/// runs first. Otherwise the first published Page Not Found page directly
/// under the site root is used: the root of the matched domain, or the first
/// published Home page.
/// </remarks>
public sealed class NotFoundPageLastChanceFinder(
    ContentFinderByConfigured404 configured404Finder,
    IPublishedContentCache publishedContentCache,
    IDocumentNavigationQueryService documentNavigationQueryService) : IContentLastChanceFinder
{
    /// <inheritdoc />
    public async Task<bool> TryFindContent(IPublishedRequestBuilder request)
    {
        if (await configured404Finder.TryFindContent(request))
        {
            return true;
        }

        IPublishedContent? root = await GetSiteRootAsync(request);
        if (root is null
            || documentNavigationQueryService.TryGetChildrenKeysOfType(root.Key, SiteContent.Aliases.NotFoundPage, out IEnumerable<Guid> notFoundPageKeys) is false)
        {
            return false;
        }

        foreach (Guid key in notFoundPageKeys)
        {
            IPublishedContent? notFoundPage = await publishedContentCache.GetByIdAsync(key);
            if (notFoundPage is not null && notFoundPage.IsPublished(request.Culture))
            {
                request.SetPublishedContent(notFoundPage);
                request.SetIs404();
                return true;
            }
        }

        return false;
    }

    private async Task<IPublishedContent?> GetSiteRootAsync(IPublishedRequestBuilder request)
    {
        if (request.Domain is not null)
        {
            return await publishedContentCache.GetByIdAsync(request.Domain.ContentId);
        }

        if (documentNavigationQueryService.TryGetRootKeysOfType(SiteContent.Aliases.HomePage, out IEnumerable<Guid> homeKeys) is false)
        {
            return null;
        }

        foreach (Guid key in homeKeys)
        {
            IPublishedContent? home = await publishedContentCache.GetByIdAsync(key);
            if (home is not null && home.IsPublished(request.Culture))
            {
                return home;
            }
        }

        return null;
    }
}
