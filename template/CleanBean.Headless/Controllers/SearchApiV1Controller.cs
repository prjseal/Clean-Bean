using Asp.Versioning;
using CleanBean.Core.Services;
using CleanBean.Headless.Startup;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Common.Attributes;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace CleanBean.Headless.Controllers;

[Route("api/v{version:apiVersion}/search")]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Search")]
[Tags("Search")]
[MapToApi(HeadlessApi.DocumentName)]
[ApiController]
public class SearchApiV1Controller(
    ISiteSearchService siteSearchService,
    IPublishedContentQuery publishedContentQuery,
    ILogger<SearchApiV1Controller> logger)
    : ControllerBase
{
    /// <summary>The same search as the Search page: matching menu items, and a page of matching pages.</summary>
    /// <param name="searchQuery">The text to search for</param>
    /// <param name="page">The page of page results to return, starting at 1</param>
    /// <param name="pageSize">The number of page results per page</param>
    [HttpGet]
    [Route("getSearchResults")]
    [ProducesResponseType(typeof(SearchResultsModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetSearchResults(string? searchQuery, int page = 1, int pageSize = SiteSearchResults.DefaultPageSize)
    {
        try
        {
            IPublishedContent? home = publishedContentQuery.HomePage();
            if (home is null)
            {
                return Ok(new SearchResultsModel());
            }

            SiteSearchResults results = await siteSearchService.SearchAsync(searchQuery, home, page, pageSize);
            return Ok(new SearchResultsModel
            {
                Term = results.Term,
                Page = results.Page,
                PageSize = results.PageSize,
                PageCount = results.PageCount,
                PagesTotal = results.PagesTotal,
                MenuItems = results.MenuItems
                    .Select(hit => new MenuItemResultModel
                    {
                        Id = hit.Item.Key,
                        Name = hit.Item.Name(),
                        Price = hit.Item.Value<decimal>("price"),
                        Group = hit.Group,
                        Category = hit.Category,
                        AnchorId = hit.AnchorId,
                    })
                    .ToList(),
                Pages = results.Pages
                    .Select(content => new PageResultModel
                    {
                        Id = content.Key,
                        Name = content.Name,
                        Url = content.Url(),
                        Title = content.Value<string>("pageTitle"),
                        Description = content.Value<string>("metaDescription"),
                    })
                    .ToList(),
            });
        }
        catch (Exception exception)
        {
            const string message = "Caught error while getting search results";
            logger.LogError(exception, "{Message}", message);
            return BadRequest(message);
        }
    }

    public class SearchResultsModel
    {
        public string Term { get; init; } = string.Empty;
        public int Page { get; init; } = 1;
        public int PageSize { get; init; } = SiteSearchResults.DefaultPageSize;
        public int PageCount { get; init; }
        public long PagesTotal { get; init; }
        public IReadOnlyList<MenuItemResultModel> MenuItems { get; init; } = [];
        public IReadOnlyList<PageResultModel> Pages { get; init; } = [];
    }

    public class MenuItemResultModel
    {
        public Guid Id { get; init; }
        public string? Name { get; init; }
        public decimal Price { get; init; }
        public string Group { get; init; } = string.Empty;
        public string Category { get; init; } = string.Empty;
        public string AnchorId { get; init; } = string.Empty;
    }

    public class PageResultModel
    {
        public Guid Id { get; init; }
        public string? Name { get; init; }
        public string? Url { get; init; }
        public string? Title { get; init; }
        public string? Description { get; init; }
    }
}
