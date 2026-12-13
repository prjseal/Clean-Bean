using System.Net;
using Microsoft.AspNetCore.Html;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Extensions;

namespace CleanBean.Core.Extensions;

/// <summary>
/// Helpers the views and the services share. Everything here reads content by
/// alias (see <see cref="SiteContent"/>), never through generated models: in a
/// package install the models are generated inside the host site, so this
/// assembly cannot reference them. Views get the typed model with
/// <see cref="RootChild{T}"/>.
/// </summary>
public static class PublishedContentExtensions
{
    /// <summary>
    /// HTML-encodes a Textarea-backed heading and converts authored line
    /// breaks to &lt;br&gt;, so editors can break a display heading
    /// (e.g. the home hero) where they want.
    /// </summary>
    public static IHtmlContent NewlinesToBreaks(this string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return HtmlString.Empty;
        }

        var encoded = WebUtility.HtmlEncode(value).Replace("\r\n", "\n").Replace("\n", "<br>");
        return new HtmlString(encoded);
    }

    /// <summary>Home's direct children.</summary>
    public static IEnumerable<IPublishedContent> RootChildren(this IPublishedContent? content)
    {
        // The "Friendly" Children() overload in Umbraco.Web.Common resolves the
        // navigation services it needs itself.
        var root = content?.Root();
        return root?.Children() ?? [];
    }

    /// <summary>
    /// Home's first child of the given model type, e.g.
    /// <c>Model.RootChild&lt;SiteSettings&gt;()</c> in a view.
    /// </summary>
    public static T? RootChild<T>(this IPublishedContent? content)
        where T : class, IPublishedContent
    {
        return content.RootChildren().OfType<T>().FirstOrDefault();
    }

    /// <summary>Home's first child with the given document type alias.</summary>
    public static IPublishedContent? RootChild(this IPublishedContent? content, string contentTypeAlias)
    {
        return content.RootChildren().FirstOrDefault(c => c.ContentType.Alias == contentTypeAlias);
    }

    /// <summary>
    /// Home's children that are pages and aren't hidden from navigation.
    /// Every page type has the Visibility composition; Site Settings doesn't.
    /// </summary>
    public static IEnumerable<IPublishedContent> TopNavigation(this IPublishedContent? content)
    {
        return content.RootChildren().Where(c =>
            c.HasProperty(SiteContent.Aliases.NaviHide) && c.Value<bool>(SiteContent.Aliases.NaviHide) is false);
    }

    /// <summary>
    /// Parses one of the Menu page's category Block Lists
    /// (<see cref="SiteContent.Aliases.FoodCategories"/> or
    /// <see cref="SiteContent.Aliases.DrinksCategories"/>): each menuCategory
    /// block becomes its title plus the published Library MenuItem elements its
    /// Element Picker resolves to (deleted and unpublished picks drop out in
    /// the converter). Empty when the menu page or the property is missing.
    /// </summary>
    public static IReadOnlyList<(string Title, IReadOnlyList<IPublishedContent> Items)> MenuCategories(this IPublishedContent? content, string categoriesAlias)
    {
        return content.MenuCategoryEntries(categoriesAlias)
            .Select(category => (category.Title, category.Items))
            .ToList();
    }

    /// <summary>
    /// Same as <see cref="MenuCategories"/>, plus each category heading's id
    /// on the Menu page ("heading-" + the first 8 hex digits of the block's
    /// content key, the id menuCategory.cshtml renders), so search results
    /// can deep-link to the category.
    /// </summary>
    public static IReadOnlyList<(string Title, string AnchorId, IPublishedElement Block, IReadOnlyList<IPublishedContent> Items)> MenuCategoryEntries(this IPublishedContent? content, string categoriesAlias)
    {
        var menuPage = content.RootChild(SiteContent.Aliases.MenuPage);
        var blocks = menuPage?.Value<BlockListModel>(categoriesAlias);
        if (blocks is null)
        {
            return [];
        }

        return blocks
            .Select(block => (
                Title: block.Content.Value<string>(SiteContent.Aliases.CategoryTitle) ?? string.Empty,
                AnchorId: "heading-" + block.ContentKey.ToString("N")[..8],
                Block: block.Content,
                Items: (IReadOnlyList<IPublishedContent>)(block.Content.Value<IEnumerable<IPublishedContent>>(SiteContent.Aliases.CategoryItems) ?? []).ToList().ToList()))
            .ToList();
    }

    /// <summary>Home and every published page below it.</summary>
    public static IEnumerable<IPublishedContent> SitePages(this IPublishedContent? content)
    {
        var root = content?.Root();
        if (root is null)
        {
            yield break;
        }

        var pending = new Stack<IPublishedContent>([root]);
        while (pending.Count > 0)
        {
            var page = pending.Pop();
            yield return page;
            foreach (var child in page.Children() ?? [])
            {
                pending.Push(child);
            }
        }
    }

    /// <summary>The Menu page's drinks categories: what the usual-order form offers.</summary>
    public static IReadOnlyList<(string Title, IReadOnlyList<IPublishedContent> Items)> DrinkCategories(this IPublishedContent? content)
    {
        return content.MenuCategories(SiteContent.Aliases.DrinksCategories);
    }

    /// <summary>The drinks-menu MenuItem with the given element key, or null.</summary>
    public static IPublishedContent? FindDrink(this IPublishedContent? content, Guid key)
    {
        return content.DrinkCategories().SelectMany(c => c.Items).FirstOrDefault(item => item.Key == key);
    }
}
