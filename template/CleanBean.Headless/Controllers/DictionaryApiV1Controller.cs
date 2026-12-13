using Asp.Versioning;
using CleanBean.Headless.Startup;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Common.Attributes;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;

namespace CleanBean.Headless.Controllers;

[Route("api/v{version:apiVersion}/dictionary")]
[ApiVersion("1.0")]
[MapToApi(HeadlessApi.DocumentName)]
[ApiExplorerSettings(GroupName = "Translation")]
[Tags("Translation")]
[ApiController]
public class DictionaryApiV1Controller(
    IDictionaryItemService dictionaryItemService,
    ILanguageService languageService,
    ILogger<DictionaryApiV1Controller> logger)
    : ControllerBase
{
    /// <summary>Every dictionary item, with its value in one language.</summary>
    /// <param name="culture">The language, as an ISO code such as en-GB. The site's default language when left out.</param>
    [HttpGet]
    [Route("getDictionaryTranslations")]
    [ProducesResponseType(typeof(IEnumerable<TranslationModel>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetDictionaryTranslations(string? culture = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(culture))
            {
                culture = await languageService.GetDefaultIsoCodeAsync();
            }

            var dictionaryItems = new List<IDictionaryItem>();
            foreach (IDictionaryItem rootItem in await dictionaryItemService.GetAtRootAsync())
            {
                dictionaryItems.Add(rootItem);
                dictionaryItems.AddRange(await dictionaryItemService.GetDescendantsAsync(rootItem.Key));
            }

            return Ok(dictionaryItems.Select(dictionaryItem => new TranslationModel
            {
                Id = dictionaryItem.Key,
                Key = dictionaryItem.ItemKey,
                Value = dictionaryItem.Translations
                    .FirstOrDefault(translation => translation.LanguageIsoCode.Equals(culture, StringComparison.OrdinalIgnoreCase))?.Value
                    ?? dictionaryItem.ItemKey,
            }));
        }
        catch (Exception exception)
        {
            const string message = "Caught error while getting translations for dictionary";
            logger.LogError(exception, "{Message}", message);
            return BadRequest(message);
        }
    }

    public class TranslationModel
    {
        public Guid? Id { get; init; }
        public string? Key { get; init; }
        public string? Value { get; init; }
    }
}
