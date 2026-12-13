using Asp.Versioning;
using CleanBean.Core;
using CleanBean.Core.Extensions;
using CleanBean.Headless.Startup;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Common.Attributes;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace CleanBean.Headless.Controllers;

[Route("api/v{version:apiVersion}/menu")]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Menu")]
[Tags("Menu")]
[MapToApi(HeadlessApi.DocumentName)]
[ApiController]
public class MenuApiV1Controller(IPublishedContentQuery publishedContentQuery) : ControllerBase
{
    /// <summary>
    /// The whole menu as the Menu page shows it: food and drinks, each a list
    /// of categories with their published items.
    /// </summary>
    [HttpGet]
    [Route("getMenu")]
    [ProducesResponseType(typeof(MenuModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetMenu()
    {
        IPublishedContent? home = publishedContentQuery.HomePage();
        IPublishedContent? menuPage = home?.RootChild(SiteContent.Aliases.MenuPage);
        if (home is null || menuPage is null)
        {
            return NotFound();
        }

        return Ok(new MenuModel
        {
            Url = menuPage.Url(),
            Groups =
            [
                BuildGroup(home, "Food", SiteContent.Aliases.FoodCategories),
                BuildGroup(home, "Drinks", SiteContent.Aliases.DrinksCategories),
            ],
        });
    }

    private static MenuGroupModel BuildGroup(IPublishedContent home, string name, string categoriesAlias)
        => new()
        {
            Name = name,
            Categories = home.MenuCategoryEntries(categoriesAlias)
                .Select(category => new MenuCategoryModel
                {
                    Title = category.Title,
                    AnchorId = category.AnchorId,
                    Icon = category.Block.Value<string>("icon"),
                    Note = category.Block.Value<string>("note"),
                    Items = category.Items.Select(BuildItem).ToList(),
                })
                .ToList(),
        };

    private static MenuItemModel BuildItem(IPublishedElement item)
        => new()
        {
            Id = item.Key,
            Name = item.Name(),
            Price = item.Value<decimal>("price"),
            // A blank Kilocalories reads as 0, which is a real value for a tea.
            Kilocalories = item.HasValue("kilocalories") ? item.Value<int>("kilocalories") : null,
            KilocalorieNote = item.Value<string>("kilocalorieNote"),
            DietaryTag = item.Value<string>("dietaryTag"),
        };

    public class MenuModel
    {
        public string? Url { get; init; }
        public IReadOnlyList<MenuGroupModel> Groups { get; init; } = [];
    }

    public class MenuGroupModel
    {
        public string Name { get; init; } = string.Empty;
        public IReadOnlyList<MenuCategoryModel> Categories { get; init; } = [];
    }

    public class MenuCategoryModel
    {
        public string Title { get; init; } = string.Empty;
        public string AnchorId { get; init; } = string.Empty;
        public string? Icon { get; init; }
        public string? Note { get; init; }
        public IReadOnlyList<MenuItemModel> Items { get; init; } = [];
    }

    public class MenuItemModel
    {
        public Guid Id { get; init; }
        public string? Name { get; init; }
        public decimal Price { get; init; }
        public int? Kilocalories { get; init; }
        public string? KilocalorieNote { get; init; }
        public string? DietaryTag { get; init; }
    }
}
