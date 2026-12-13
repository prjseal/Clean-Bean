using CleanBean.Core;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace CleanBean.Headless.Controllers;

/// <summary>Finds the site's published Home page, the starting point for the menu and the search.</summary>
internal static class HomePageAccessor
{
    public static IPublishedContent? HomePage(this IPublishedContentQuery publishedContentQuery)
        => publishedContentQuery.ContentAtRoot().FirstOrDefault(content => content.ContentType.Alias == SiteContent.Aliases.HomePage);
}
