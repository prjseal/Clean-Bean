using CleanBean.Core.Extensions;
using UmbracoConstants = Umbraco.Cms.Core.Constants;
using Umbraco.Cms.Core.Dictionary;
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
/// published Menu page are kept. That also drops unpublished, trashed and unused elements.
/// The index only holds an item's own text, so words that name a menu category ("coffee") or a
/// dietary label ("vegan", "vegetarian") are matched here, against the Menu page: "vegan" lists
/// every vegan item, and "iced coffee" lists the Coffee items that the index matches for "iced".</item>
/// <item>Pages: the <c>PublishedContent</c> index, leaving out Site Settings and every page with
/// <c>noIndex</c> turned on (search, the member area, Page Not Found). Both exclusions are filters in the
/// query, not checks on the results, so the total and the paging stay correct. Protected pages are left
/// out by Umbraco Search itself, because no access context is passed.</item>
/// </list>
/// Accents are folded on both sides (see <c>SearchIndexComposer</c> for the index), so "cafe" finds "café".
/// </summary>
public sealed class SiteSearchService(
    ISearcherResolver searcherResolver,
    IContentTypeService contentTypeService,
    IPublishedContentCache publishedContentCache,
    ICultureDictionaryFactory cultureDictionaryFactory) : ISiteSearchService
{
    // Content is read by alias: this assembly cannot reference the generated models.
    private const string MenuItemTypeAlias = SiteContent.Aliases.MenuItem;
    private const int MaxMenuHits = 100;
    private static readonly string[] ExcludedPageTypeAliases = [SiteContent.Aliases.SiteSettings];
    private const string DietaryTagVegan = "VE";
    private const string DietaryTagVegetarian = "V";
    private static readonly (string CategoriesAlias, string Group)[] MenuGroups = [(SiteContent.Aliases.FoodCategories, "Food"), (SiteContent.Aliases.DrinksCategories, "Drinks")];

    public async Task<SiteSearchResults> SearchAsync(string? term, IPublishedContent currentPage, int page = 1, int pageSize = SiteSearchResults.DefaultPageSize)
    {
        // Accents are folded in the index, so fold them in the search too.
        term = SearchText.Fold(term?.Trim() ?? string.Empty);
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

        var hits = (await SearchMenuIndexAsync(term, menuItemTypeKey.Value))
            .Select(key => onMenu.GetValueOrDefault(key))
            .OfType<MenuSearchHit>()
            .ToList();

        // Words that start a category name or a dietary label select by that label;
        // any other words must still match the item's own text in the index.
        string[] words = SearchText.Words(term);
        var dietaryLabels = DietaryLabels();
        string[] labelWords = words
            .Where(word => word.Length >= SearchText.MinLabelWordLength)
            .Where(word => onMenu.Values.Any(hit => LabelMatches(word, hit, dietaryLabels)))
            .ToArray();
        if (labelWords.Length > 0)
        {
            var byLabel = onMenu.Values.Where(hit => labelWords.All(word => LabelMatches(word, hit, dietaryLabels)));
            string[] otherWords = words.Except(labelWords).ToArray();
            if (otherWords.Length > 0)
            {
                var textMatches = (await SearchMenuIndexAsync(string.Join(' ', otherWords), menuItemTypeKey.Value)).ToHashSet();
                byLabel = byLabel.Where(hit => textMatches.Contains(hit.Item.Key));
            }

            hits.AddRange(byLabel);
        }

        return hits.DistinctBy(hit => hit.Item.Key).ToList();
    }

    // The keys of the MenuItem elements whose own text matches the query.
    private async Task<IEnumerable<Guid>> SearchMenuIndexAsync(string query, Guid menuItemTypeKey)
    {
        ISearcher searcher = searcherResolver.GetRequiredSearcher(UmbracoConstants.Search.IndexAliases.DraftElements);
        var result = await searcher.SearchAsync(
            UmbracoConstants.Search.IndexAliases.DraftElements,
            query: query,
            filters: [new KeywordFilter(UmbracoConstants.Search.FieldNames.ContentTypeId, [menuItemTypeKey.ToString()], false)],
            skip: 0,
            take: MaxMenuHits);

        return result.Documents
            .Where(document => document.ObjectType is UmbracoObjectTypes.Element)
            .Select(document => document.Id);
    }

    // The words of each dietary tag's labels: the dictionary items the menu shows,
    // and the English words. A vegan item is vegetarian too.
    private Dictionary<string, string[]> DietaryLabels()
    {
        ICultureDictionary dictionary = cultureDictionaryFactory.CreateDictionary();
        string[] Label(string key, string english) => SearchText.Words($"{dictionary[key]} {english}");
        string[] vegetarian = Label("Menu.Vegetarian", "vegetarian");
        return new Dictionary<string, string[]>
        {
            [DietaryTagVegan] = [.. Label("Menu.Vegan", "vegan"), .. vegetarian],
            [DietaryTagVegetarian] = vegetarian,
        };
    }

    private static bool LabelMatches(string word, MenuSearchHit hit, Dictionary<string, string[]> dietaryLabels) =>
        SearchText.StartsAWordOf(word, SearchText.Words(hit.Category))
        || (hit.Item.Value<string>(SiteContent.Aliases.DietaryTag) is { } tag
            && dietaryLabels.TryGetValue(tag, out var label)
            && SearchText.StartsAWordOf(word, label));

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
