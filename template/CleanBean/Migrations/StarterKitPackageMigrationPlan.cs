using Umbraco.Cms.Core.Packaging;

namespace CleanBean.Migrations;

/// <summary>
/// What installing the package does to a site, once: imports the schema,
/// content, Library elements and media from the embedded package.zip, then
/// makes the two changes a package.zip cannot carry.
/// </summary>
public class StarterKitPackageMigrationPlan : PackageMigrationPlan
{
    public StarterKitPackageMigrationPlan()
        : base(StarterKit.PackageName)
    {
    }

    protected override void DefinePlan()
    {
        // Never edit a step that has shipped: add new steps to the end.
        To<ImportPackageXmlMigration>(new Guid("5B0C1A0E-7E0B-4E0F-9B5D-0B1E4E9D7A11"));
        To<AddMemberUsualPropertiesMigration>(new Guid("0D4B3C52-6F3A-4C0E-8B1A-3B6C1F0E2D22"));
        To<CopyDictionaryToDefaultLanguageMigration>(new Guid("A9E2F7C3-1D54-4B7A-9C3E-5F2A8D6B4C33"));
    }
}
