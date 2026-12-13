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

namespace CleanBean.Migrations;

/// <summary>
/// Adds the six "your usual" properties to the stock Member type. A member's
/// saved usual order is stored on their own member record, and a package.zip
/// does not carry member types, so the package adds the properties here. On a
/// site made from the template, uSync creates the same properties, with the
/// same keys, from uSync/v17/MemberTypes/member.config.
/// </summary>
public class AddMemberUsualPropertiesMigration : AsyncPackageMigrationBase
{
    private const string MemberTypeAlias = "Member";
    private const string GroupAlias = "yourUsual";
    private const string GroupName = "Your usual";

    // (key, alias, name, built-in data type, editor alias, sort order, description). The keys
    // match the uSync file, so both install paths give the same member type.
    private static readonly (string Key, string Alias, string Name, int DataTypeId, string EditorAlias, int SortOrder, string Description)[] Properties =
    [
        ("2856caa4-9238-4faf-8b20-4aa9a7486359", "usualDrink", "Usual Drink", Constants.DataTypes.Textbox, Constants.PropertyEditors.Aliases.TextBox, 100,
            "Stores the key of the picked menu item, not a drink name. It is resolved to a name when the page renders."),
        ("32b1b7bc-7d7e-460c-9868-ac22d2ea5460", "usualMilk", "Usual Milk", Constants.DataTypes.Textbox, Constants.PropertyEditors.Aliases.TextBox, 200,
            "One of the milk options the usual order form offers."),
        ("2f6b9f2a-0348-42e8-9966-bc49afb39dfc", "usualSize", "Usual Size", Constants.DataTypes.Textbox, Constants.PropertyEditors.Aliases.TextBox, 300,
            "One of the sizes the usual order form offers."),
        ("916560b4-f48f-48ed-ae37-3b348c2ef034", "usualExtraShot", "Usual Extra Shot", Constants.DataTypes.Boolean, Constants.PropertyEditors.Aliases.Boolean, 400,
            "Whether their usual order adds an extra espresso shot."),
        ("60a7c88d-2d50-43ec-a010-df645578014d", "usualAddBake", "Usual Add Bake", Constants.DataTypes.Boolean, Constants.PropertyEditors.Aliases.Boolean, 500,
            "Whether their usual order adds a Morning Bake."),
        ("a1e58f17-ef19-4657-b1dd-5a33de0253e3", "usualNotes", "Usual Notes", Constants.DataTypes.Textarea, Constants.PropertyEditors.Aliases.TextArea, 600,
            "Free text extras, e.g. \"oat milk, extra hot\"."),
    ];

    private readonly IMemberTypeService _memberTypeService;
    private readonly IShortStringHelper _shortStringHelper;
    private readonly ILogger<AddMemberUsualPropertiesMigration> _logger;

    public AddMemberUsualPropertiesMigration(
        IPackagingService packagingService,
        IMediaService mediaService,
        MediaFileManager mediaFileManager,
        MediaUrlGeneratorCollection mediaUrlGenerators,
        IShortStringHelper shortStringHelper,
        IContentTypeBaseServiceProvider contentTypeBaseServiceProvider,
        IMigrationContext context,
        IOptions<PackageMigrationSettings> packageMigrationSettings,
        IMemberTypeService memberTypeService,
        ILogger<AddMemberUsualPropertiesMigration> logger)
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
        _memberTypeService = memberTypeService;
        _shortStringHelper = shortStringHelper;
        _logger = logger;
    }

    protected override async Task MigrateAsync()
    {
        IMemberType? memberType = _memberTypeService.Get(MemberTypeAlias);
        if (memberType is null)
        {
            _logger.LogWarning("The '{Alias}' member type was not found, so the usual order properties were not added.", MemberTypeAlias);
            return;
        }

        var added = 0;
        foreach (var property in Properties)
        {
            if (memberType.PropertyTypeExists(property.Alias))
            {
                continue;
            }

            var propertyType = new PropertyType(_shortStringHelper, property.EditorAlias, ValueStorage(property.EditorAlias), property.Alias)
            {
                Key = new Guid(property.Key),
                Name = property.Name,
                DataTypeId = property.DataTypeId,
                Description = property.Description,
                SortOrder = property.SortOrder,
                Mandatory = false,
            };

            memberType.AddPropertyType(propertyType, GroupAlias, GroupName);
            added++;
        }

        if (added == 0)
        {
            return;
        }

        await _memberTypeService.UpdateAsync(memberType, Constants.Security.SuperUserKey);
        _logger.LogInformation("Added {Count} usual order properties to the '{Alias}' member type.", added, MemberTypeAlias);
    }

    private static ValueStorageType ValueStorage(string editorAlias) => editorAlias switch
    {
        Constants.PropertyEditors.Aliases.Boolean => ValueStorageType.Integer,
        Constants.PropertyEditors.Aliases.TextArea => ValueStorageType.Ntext,
        _ => ValueStorageType.Nvarchar,
    };
}
