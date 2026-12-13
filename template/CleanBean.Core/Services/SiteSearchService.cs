using CleanBean.Core.Extensions;
using UmbracoConstants = Umbraco.Cms.Core.Constants;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Search;
using Umbraco.Cms.Core.Search.Querying.Filtering;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace CleanBean.Core.Services;

/// <summary>A menu item that matched a search, with where it sits on the Menu page.</summary>
/// <param name="Item">The published MenuItem Library element.</param>
/// <param name="Group">"Food" or "Drinks".</param>
/// <param name="Category">The menu category the item is listed under.</param>
/// <param name="AnchorId">The category heading's id on the Menu page, for a deep link.</param>
/// <param name="CategoryBlock">The menuCategory block's content (icon, note), to render the category as the Menu page does.</param>
public sealed record MenuSearchHit(IPublishedElement Item, string Group, string Category, string AnchorId, IPublishedElement CategoryBlock);

/// <summary>The results of one search: matching menu items, and a page of matching pages.</summary>
public sealed record SiteSearchResults(
    string Term,
    IReadOnlyList<MenuSearchHit> MenuItems,
    IReadOnlyList<IPublishedContent> Pages,
    long PagesTotal,
    int Page,
    int PageSize)
{
    public const int DefaultPageSize = 10;

    public bool HasResults => MenuItems.Count > 0 || Pages.Count > 0;

    public int PageCount => PagesTotal == 0 ? 0 : (int)Math.Ceiling(PagesTotal / (double)PageSize);

    public static SiteSearchResults Empty(string term, int page, int pageSize) => new(term, [], [], 0, page, pageSize);
}

/// <summary>
/// Site search on Umbraco Search (<see cref="ISearcher"/>, with Examine as the default provider).
/// </summary>
public interface ISiteSearchService
{
    /// <param name="term">The text to search for.</param>
    /// <param name="currentPage">Any published page of the site; used to find the Menu page and the site's pages.</param>
    /// <param name="page">The page of page-results to return, starting at 1.</param>
    /// <param name="pageSize">The number of page-results per page.</param>
    Task<SiteSearchResults> SearchAsync(string? term, IPublishedContent currentPage, int page = 1, int pageSize = SiteSearchResults.DefaultPageSize);
}

/// <summary>
/// Searches two Umbraco Search indexes:
/// <list type="bullet">
/// <item>Menu items: <c>MenuItem</c> elements live in the Elements Library, and Umbraco 19 only indexes
/// Library elements in the <c>DraftElements</c> index (there is no published elements index). So the
/// search runs there, filtered to the MenuItem type, and only the hits that are actually picked onto the
/// published Menu page are kept. That also drops unpublished, trashed and unused elements.</item>
/// <item>Pages: the <c>PublishedContent</c> index, leaving out Site Settings and every page with
/// <c>noIndex</c> turned on (search, the member area, Page Not Found). Both exclusions are filters in the
/// query, not checks on the results, so the total and the paging stay correct. Protected pages are left
/// out by Umbraco Search itself, because no access context is passed.</item>
/// </list>
/// </summary>
public sealed class SiteSearchService(
    ISearcherResolver searcherResolver,
    IContentTypeService contentTypeService,
    IPublishedContentCache publishedContentCache) : ISiteSearchService
{
    // Content is read by alias: this assembly cannot reference the generated models.
    private const string MenuItemTypeAlias = SiteContent.Aliases.MenuItem;
    private const int MaxMenuHits = 100;
    private static readonly string[] ExcludedPageTypeAliases = [SiteContent.Aliases.SiteSettings];
    private static readonly (string CategoriesAlias, string Group)[] MenuGroups = [(SiteContent.Aliases.FoodCategories, "Food"), (SiteContent.Aliases.DrinksCategories, "Drinks")];

    public async Task<SiteSearchResults> SearchAsync(string? term, IPublishedContent currentPage, int page = 1, int pageSize = SiteSearchResults.DefaultPageSize)
    {
        term = term?.Trim() ?? string.Empty;
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        if (term.Length == 0)
        {
            return SiteSearchResults.Empty(term, page, pageSize);
        }

        IReadOnlyList<MenuSearchHit> menuItems = await SearchMenuAsync(term, currentPage);
        (IReadOnlyList<IPublishedContent> pages, long total) = await SearchPagesAsync(term, currentPage, page, pageSize);

        return new SiteSearchResults(term, menuItems, pages, total, page, pageSize);
    }

    private async Task<IReadOnlyList<MenuSearchHit>> SearchMenuAsync(string term, IPublishedContent currentPage)
    {
        // Where each published menu item sits on the Menu page, keyed by element key.
        var onMenu = new Dictionary<Guid, MenuSearchHit>();
        foreach ((var categories, string group) in MenuGroups)
        {
            foreach (var category in currentPage.MenuCategoryEntries(categories))
            {
                foreach (var item in category.Items)
                {
                    onMenu.TryAdd(item.Key, new MenuSearchHit(item, group, category.Title, category.AnchorId, category.Block));
                }
            }
        }

        Guid? menuItemTypeKey = contentTypeService.Get(MenuItemTypeAlias)?.Key;
        if (onMenu.Count == 0 || menuItemTypeKey is null)
        {
            return [];
        }

        ISearcher searcher = searcherResolver.GetRequiredSearcher(UmbracoConstants.Search.IndexAliases.DraftElements);
        var result = await searcher.SearchAsync(
            UmbracoConstants.Search.IndexAliases.DraftElements,
            query: term,
            filters: [new KeywordFilter(UmbracoConstants.Search.FieldNames.ContentTypeId, [menuItemTypeKey.Value.ToString()], false)],
            skip: 0,
            take: MaxMenuHits);

        return result.Documents
            .Where(document => document.ObjectType is UmbracoObjectTypes.Element)
            .Select(document => onMenu.GetValueOrDefault(document.Id))
            .OfType<MenuSearchHit>()
            .DistinctBy(hit => hit.Item.Key)
            .ToList();
    }

    private async Task<(IReadOnlyList<IPublishedContent> Pages, long Total)> SearchPagesAsync(string term, IPublishedContent currentPage, int page, int pageSize)
    {
        var filters = new List<Filter>();

        var excludedTypeKeys = ExcludedPageTypeAliases
            .Select(alias => contentTypeService.Get(alias)?.Key.ToString())
            .OfType<string>()
            .ToArray();
        if (excludedTypeKeys.Length > 0)
        {
            filters.Add(new KeywordFilter(UmbracoConstants.Search.FieldNames.ContentTypeId, excludedTypeKeys, true));
        }

        var noIndexKeys = currentPage.SitePages()
            .Where(p => p.HasProperty(SiteContent.Aliases.NoIndex) && p.Value<bool>(SiteContent.Aliases.NoIndex))
            .Select(p => p.Key.ToString())
            .ToArray();
        if (noIndexKeys.Length > 0)
        {
            filters.Add(new KeywordFilter(UmbracoConstants.Search.FieldNames.Id, noIndexKeys, true));
        }

        ISearcher searcher = searcherResolver.GetRequiredSearcher(UmbracoConstants.Search.IndexAliases.PublishedContent);
        var result = await searcher.SearchAsync(
            UmbracoConstants.Search.IndexAliases.PublishedContent,
            query: term,
            filters: filters,
            skip: (page - 1) * pageSize,
            take: pageSize);

        var pages = new List<IPublishedContent>();
        foreach (var document in result.Documents)
        {
            if (document.ObjectType is not UmbracoObjectTypes.Document)
            {
                continue;
            }

            var content = await publishedContentCache.GetByIdAsync(document.Id);
            if (content is not null)
            {
                pages.Add(content);
            }
        }

        return (pages, result.Total);
    }
}
