using CleanBean.Core.Extensions;
using Examine;
using Examine.Search;
using UmbracoConstants = Umbraco.Cms.Core.Constants;
using Umbraco.Cms.Core.Dictionary;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Infrastructure.Examine;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace CleanBean.Core.Services;

/// <summary>A menu item that matched a search, with where it sits on the Menu page.</summary>
/// <param name="Item">The published Menu Item node.</param>
/// <param name="Group">"Food" or "Drinks".</param>
/// <param name="Category">The menu category the item is listed under.</param>
/// <param name="AnchorId">The category heading's id on the Menu page, for a deep link.</param>
/// <param name="CategoryBlock">The menuCategory block's content (icon, note), to render the category as the Menu page does.</param>
public sealed record MenuSearchHit(IPublishedContent Item, string Group, string Category, string AnchorId, IPublishedElement CategoryBlock);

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
/// Site search on Examine, Umbraco 17's built-in search.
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
/// Two searches of Examine's external index, which holds published content
/// and leaves out protected pages:
/// <list type="bullet">
/// <item>Menu items: nodes of the Menu Item type. Only the hits that are picked onto the published Menu
/// page are kept, which drops items no category uses. The index only holds an item's own text, so words
/// that name a menu category ("coffee") or a dietary label ("vegan", "vegetarian") are matched here,
/// against the Menu page: "vegan" lists every vegan item, and "iced coffee" lists the Coffee items that
/// the index matches for "iced".</item>
/// <item>Pages: everything else, leaving out Site Settings, the menu item nodes and every page with
/// <c>noIndex</c> turned on (search, the member area, Page Not Found). The exclusions are part of the
/// query, not checks on the results, so the total and the paging stay correct.</item>
/// </list>
/// Accents are folded on both sides (see <c>SearchIndexComposer</c> for the index), so "cafe" finds "café".
/// </summary>
public sealed class SiteSearchService(
    IExamineManager examineManager,
    IPublishedContentCache publishedContentCache,
    ICultureDictionaryFactory cultureDictionaryFactory) : ISiteSearchService
{
    // Content is read by alias: this assembly cannot reference the generated models.
    private const int MaxMenuHits = 100;
    private const string KeyFieldName = "__Key";
    private static readonly string[] ExcludedPageTypeAliases = [SiteContent.Aliases.SiteSettings, SiteContent.Aliases.MenuItem, SiteContent.Aliases.MenuItems];
    private const string DietaryTagVegan = "VE";
    private const string DietaryTagVegetarian = "V";
    private static readonly (string CategoriesAlias, string Group)[] MenuGroups = [(SiteContent.Aliases.FoodCategories, "Food"), (SiteContent.Aliases.DrinksCategories, "Drinks")];

    public Task<SiteSearchResults> SearchAsync(string? term, IPublishedContent currentPage, int page = 1, int pageSize = SiteSearchResults.DefaultPageSize)
    {
        // Accents are folded in the index, so fold them in the search too.
        term = SearchText.Fold(term?.Trim() ?? string.Empty);
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        if (term.Length == 0 || examineManager.TryGetIndex(UmbracoConstants.UmbracoIndexes.ExternalIndexName, out IIndex? index) is false)
        {
            return Task.FromResult(SiteSearchResults.Empty(term, page, pageSize));
        }

        // The fields to search are read from the index on every search. Left to
        // itself, Examine remembers the field list from its first search, and on
        // a new site that is before any content exists, so every search would
        // find nothing until the site was restarted.
        string[] fields = index is IIndexStats stats
            ? stats.GetFieldNames().Where(field => field.StartsWith("__", StringComparison.Ordinal) is false).ToArray()
            : [];
        if (fields.Length == 0)
        {
            return Task.FromResult(SiteSearchResults.Empty(term, page, pageSize));
        }

        IReadOnlyList<MenuSearchHit> menuItems = SearchMenu(index.Searcher, term, fields, currentPage);
        (IReadOnlyList<IPublishedContent> pages, long total) = SearchPages(index.Searcher, term, fields, currentPage, page, pageSize);

        return Task.FromResult(new SiteSearchResults(term, menuItems, pages, total, page, pageSize));
    }

    private IReadOnlyList<MenuSearchHit> SearchMenu(ISearcher searcher, string term, string[] fields, IPublishedContent currentPage)
    {
        // Where each published menu item sits on the Menu page, keyed by its key.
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

        if (onMenu.Count == 0)
        {
            return [];
        }

        var hits = SearchMenuIndex(searcher, term, fields)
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
                var textMatches = SearchMenuIndex(searcher, string.Join(' ', otherWords), fields).ToHashSet();
                byLabel = byLabel.Where(hit => textMatches.Contains(hit.Item.Key));
            }

            hits.AddRange(byLabel);
        }

        return hits.DistinctBy(hit => hit.Item.Key).ToList();
    }

    // The keys of the Menu Item nodes whose own text matches the query.
    private static IEnumerable<Guid> SearchMenuIndex(ISearcher searcher, string query, string[] fields)
    {
        ISearchResults results = searcher
            .CreateQuery(IndexTypes.Content)
            .NodeTypeAlias(SiteContent.Aliases.MenuItem)
            .And().ManagedQuery(query, fields)
            .Execute(QueryOptions.SkipTake(0, MaxMenuHits));

        return results.Select(KeyOf).OfType<Guid>();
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

    private (IReadOnlyList<IPublishedContent> Pages, long Total) SearchPages(ISearcher searcher, string term, string[] fields, IPublishedContent currentPage, int page, int pageSize)
    {
        IBooleanOperation query = searcher
            .CreateQuery(IndexTypes.Content)
            .ManagedQuery(term, fields)
            .Not().GroupedOr([ExamineFieldNames.ItemTypeFieldName], ExcludedPageTypeAliases);

        var noIndexKeys = currentPage.SitePages()
            .Where(p => p.HasProperty(SiteContent.Aliases.NoIndex) && p.Value<bool>(SiteContent.Aliases.NoIndex))
            .Select(p => p.Key.ToString())
            .ToArray();
        if (noIndexKeys.Length > 0)
        {
            query = query.Not().GroupedOr([KeyFieldName], noIndexKeys);
        }

        ISearchResults results = query.Execute(QueryOptions.SkipTake((page - 1) * pageSize, pageSize));

        var pages = new List<IPublishedContent>();
        foreach (ISearchResult result in results)
        {
            if (KeyOf(result) is Guid key && publishedContentCache.GetById(key) is IPublishedContent content)
            {
                pages.Add(content);
            }
        }

        return (pages, results.TotalItemCount);
    }

    private static Guid? KeyOf(ISearchResult result)
        => result.Values.TryGetValue(KeyFieldName, out var value) && Guid.TryParse(value, out Guid key) ? key : null;
}
