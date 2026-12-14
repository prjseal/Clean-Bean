namespace CleanBean.Core;

/// <summary>
/// Well-known content of the starter kit: the keys of its pages (fixed by the
/// uSync files and the package export, so every install has the same ones) and
/// the aliases the code reads content by.
/// </summary>
public static class SiteContent
{
    public static readonly Guid HomePage = new("f4b47178-c657-4d54-9eb7-be5351a03add");
    public static readonly Guid LoginPage = new("bf5aed0a-d83a-4f96-9ff0-0824802e5c90");
    public static readonly Guid DashboardPage = new("506c7a90-ea12-4fb2-b653-538ffb93944e");
    public static readonly Guid MessagesPage = new("980f4c06-ce1d-4b4a-ac71-4d51405ddb9a");
    public static readonly Guid UsualOrderPage = new("b9eea684-7c8f-4944-8d8e-69ded57ab534");
    public static readonly Guid PlaceOrderPage = new("ee50387d-183c-4967-a189-5e0250e9796d");
    public static readonly Guid MemberPerksPage = new("6ad8fcbd-7464-466e-8230-8079d1252c43");
    public static readonly Guid ForgotPasswordPage = new("19aa33a6-a0a3-458f-a80a-8eb52624f433");
    public static readonly Guid ResetPasswordPage = new("fb3d637e-04f7-43b4-b854-3c4f1d54ee3c");

    /// <summary>Member group gating the member area; role name == group name.</summary>
    public const string CustomersGroup = "Customers";

    /// <summary>The stock member type's alias: registration creates plain Members.</summary>
    public const string MemberTypeAlias = "Member";

    /// <summary>Document type, element type and property aliases the code reads by.</summary>
    public static class Aliases
    {
        public const string HomePage = "homePage";
        public const string SiteSettings = "siteSettings";
        public const string MenuPage = "menuPage";
        public const string MenuItem = "menuItem";

        /// <summary>The folder under Home that holds the menu item nodes.</summary>
        public const string MenuItems = "menuItems";
        public const string NotFoundPage = "notFoundPage";

        public const string FoodCategories = "foodCategories";
        public const string DrinksCategories = "drinksCategories";
        public const string CategoryTitle = "title";
        public const string CategoryItems = "items";
        public const string DietaryTag = "dietaryTag";

        public const string NaviHide = "umbracoNaviHide";
        public const string NoIndex = "noIndex";
    }
}
