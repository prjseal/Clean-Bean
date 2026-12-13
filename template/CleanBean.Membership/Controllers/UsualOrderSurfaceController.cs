using CleanBean.Core;
using CleanBean.Core.Composing;
using CleanBean.Core.Extensions;
using CleanBean.Membership.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.Common.Filters;
using Umbraco.Cms.Web.Website.Controllers;

namespace CleanBean.Membership.Controllers;

/// <summary>
/// Persists the "your usual" form to the 6 usual* properties on the
/// member's own node (see the Member type in uSync/v19/MemberTypes).
/// </summary>
public class UsualOrderSurfaceController : SurfaceController
{
    private readonly IMemberManager _memberManager;
    private readonly IMemberService _memberService;
    private readonly ILogger<UsualOrderSurfaceController> _logger;

    public UsualOrderSurfaceController(
        IUmbracoContextAccessor umbracoContextAccessor,
        IUmbracoDatabaseFactory databaseFactory,
        ServiceContext services,
        AppCaches appCaches,
        IProfilingLogger profilingLogger,
        IPublishedUrlProvider publishedUrlProvider,
        IMemberManager memberManager,
        IMemberService memberService,
        ILogger<UsualOrderSurfaceController> logger)
        : base(umbracoContextAccessor, databaseFactory, services, appCaches, profilingLogger, publishedUrlProvider)
    {
        _memberManager = memberManager;
        _memberService = memberService;
        _logger = logger;
    }

    // Scoped to the Customers group so the controller's authorization can't
    // silently diverge from the page gating if more groups ever exist
    // (security review F13).
    [UmbracoMemberAuthorize("", SiteContent.CustomersGroup, "")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ValidateUmbracoFormRouteString]
    public async Task<IActionResult> HandleSaveUsual(UsualOrderFormModel model)
    {
        // The drink must be a real drinks-menu Library element: its key GUID,
        // resolvable through the Menu page's drinksCategories.
        if (!Guid.TryParse(model.Drink, out Guid drinkKey) || CurrentPage.FindDrink(drinkKey) is null)
        {
            ModelState.AddModelError("Drink", "Choose a drink from the menu.");
        }

        // Milk/size must be options the form actually renders (F14 —
        // defense-in-depth and data hygiene; output is encoded regardless).
        // Form-level errors: both are selects the view has no per-field
        // error slot for, and only a tampered POST can fail this.
        if (!UsualOrderOptions.Milk.Contains(model.Milk, StringComparer.Ordinal))
        {
            ModelState.AddModelError(string.Empty, "Choose a milk from the list.");
        }

        if (!UsualOrderOptions.Size.Contains(model.Size, StringComparer.Ordinal))
        {
            ModelState.AddModelError(string.Empty, "Choose a size from the list.");
        }

        if (!ModelState.IsValid)
        {
            return CurrentUmbracoPage();
        }

        MemberIdentityUser? user = await _memberManager.GetCurrentMemberAsync();
        IMember? member = user is null ? null : (await _memberService.GetByKeysAsync(user.Key)).FirstOrDefault();
        if (member is null)
        {
            return RedirectToUmbracoPage(SiteContent.LoginPage);
        }

        // Sentinel for content-model drift: SetValue throws on an unknown
        // property alias, so a Member type that never received the usual*
        // properties (an environment whose uSync import hasn't run — the
        // live white-screen incident) must fail as a friendly form error,
        // not a 500.
        if (!member.HasProperty("usualDrink"))
        {
            _logger.LogError(
                "Member type is missing the usual* properties — run a uSync import on this environment.");
            ModelState.AddModelError(
                string.Empty, "Saving isn't available right now — please try again later.");
            return CurrentUmbracoPage();
        }

        member.SetValue("usualDrink", drinkKey.ToString("D"));
        member.SetValue("usualMilk", model.Milk);
        member.SetValue("usualSize", model.Size);
        member.SetValue("usualExtraShot", model.ExtraShot);
        member.SetValue("usualAddBake", model.AddBake);
        member.SetValue("usualNotes", model.Notes ?? string.Empty);
        _memberService.Save(member);

        TempData["UsualSaved"] = true;
        return RedirectToCurrentUmbracoUrl();
    }
}
