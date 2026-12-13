namespace CleanBean.Core;

/// <summary>The backoffice "Café" section (the staff inbox) and who may see it.</summary>
public static class CafeSection
{
    /// <summary>
    /// The section's alias, the same string as in the Backoffice project's
    /// wwwroot/App_Plugins/CafeInbox/umbraco-package.json.
    /// </summary>
    public const string Alias = "Cafe.Section";

    /// <summary>The user group that gets the section. Admins get it too.</summary>
    public const string StaffGroupAlias = "cafeStaff";
    public const string StaffGroupName = "Café staff";
}
