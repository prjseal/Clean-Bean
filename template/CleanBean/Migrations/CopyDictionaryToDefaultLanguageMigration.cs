using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Packaging;
using Umbraco.Extensions;

namespace CleanBean.Migrations;

/// <summary>
/// The starter kit's dictionary items are written in English (United Kingdom),
/// the language of the site they were exported from. A new Umbraco site's
/// default language is English (United States), and the pages are not varied
/// by language, so they ask the dictionary for the default language's text and
/// would get none. This step copies each item's en-GB text to the site's
/// default language, wherever that language has no text yet.
/// </summary>
public class CopyDictionaryToDefaultLanguageMigration : AsyncPackageMigrationBase
{
    private const string SourceIsoCode = "en-GB";

    private readonly IDictionaryItemService _dictionaryItemService;
    private readonly ILanguageService _languageService;
    private readonly ILogger<CopyDictionaryToDefaultLanguageMigration> _logger;

    public CopyDictionaryToDefaultLanguageMigration(
        IPackagingService packagingService,
        IMediaService mediaService,
        MediaFileManager mediaFileManager,
        MediaUrlGeneratorCollection mediaUrlGenerators,
        IShortStringHelper shortStringHelper,
        IContentTypeBaseServiceProvider contentTypeBaseServiceProvider,
        IMigrationContext context,
        IOptions<PackageMigrationSettings> packageMigrationSettings,
        IDictionaryItemService dictionaryItemService,
        ILanguageService languageService,
        ILogger<CopyDictionaryToDefaultLanguageMigration> logger)
        : base(
            packagingService,
            mediaService,
            mediaFileManager,
            mediaUrlGenerators,
            shortStringHelper,
            contentTypeBaseServiceProvider,
            context,
            packageMigrationSettings)
    {
        _dictionaryItemService = dictionaryItemService;
        _languageService = languageService;
        _logger = logger;
    }

    protected override async Task MigrateAsync()
    {
        string defaultIsoCode = await _languageService.GetDefaultIsoCodeAsync();
        if (defaultIsoCode.InvariantEquals(SourceIsoCode))
        {
            return;
        }

        ILanguage? defaultLanguage = await _languageService.GetAsync(defaultIsoCode);
        if (defaultLanguage is null)
        {
            return;
        }

        var items = new List<IDictionaryItem>();
        foreach (IDictionaryItem rootItem in await _dictionaryItemService.GetAtRootAsync())
        {
            items.Add(rootItem);
            items.AddRange(await _dictionaryItemService.GetDescendantsAsync(rootItem.Key));
        }

        var copied = 0;
        foreach (IDictionaryItem item in items)
        {
            string? source = item.Translations.FirstOrDefault(t => t.LanguageIsoCode.InvariantEquals(SourceIsoCode))?.Value;
            string? existing = item.Translations.FirstOrDefault(t => t.LanguageIsoCode.InvariantEquals(defaultIsoCode))?.Value;
            if (string.IsNullOrEmpty(source) || !string.IsNullOrEmpty(existing))
            {
                continue;
            }

            item.AddOrUpdateDictionaryValue(defaultLanguage, source);
            await _dictionaryItemService.UpdateAsync(item, Constants.Security.SuperUserKey);
            copied++;
        }

        if (copied > 0)
        {
            _logger.LogInformation(
                "Copied the {Source} text of {Count} dictionary items to the site's default language, {Default}.",
                SourceIsoCode, copied, defaultIsoCode);
        }
    }
}
