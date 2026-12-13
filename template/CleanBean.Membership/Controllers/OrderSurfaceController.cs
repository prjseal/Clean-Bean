using CleanBean.Core;
using CleanBean.Core.Composing;
using CleanBean.Core.Extensions;
using CleanBean.Membership.Models;
using CleanBean.Core.Persistence;
using CleanBean.Core.Services;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.Common.Filters;
using Umbraco.Cms.Web.Website.Controllers;
using Umbraco.Extensions;

namespace CleanBean.Membership.Controllers;

/// <summary>
/// The Place Order page's form. The order is the member's saved usual plus a
/// pickup time; it's copied into cleanBeanOrder as it is right now, so later
/// edits to the usual don't change past orders.
/// </summary>
public class OrderSurfaceController : SurfaceController
{
    private readonly IMemberManager _memberManager;
    private readonly OrderService _orderService;

    public OrderSurfaceController(
        IUmbracoContextAccessor umbracoContextAccessor,
        IUmbracoDatabaseFactory databaseFactory,
        ServiceContext services,
        AppCaches appCaches,
        IProfilingLogger profilingLogger,
        IPublishedUrlProvider publishedUrlProvider,
        IMemberManager memberManager,
        OrderService orderService)
        : base(umbracoContextAccessor, databaseFactory, services, appCaches, profilingLogger, publishedUrlProvider)
    {
        _memberManager = memberManager;
        _orderService = orderService;
    }

    [UmbracoMemberAuthorize("", SiteContent.CustomersGroup, "")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ValidateUmbracoFormRouteString]
    public async Task<IActionResult> HandlePlaceOrder(OrderFormModel model)
    {
        if (!OrderOptions.Pickup.Contains(model.Pickup, StringComparer.Ordinal))
        {
            ModelState.AddModelError(string.Empty, "Choose a pickup time from the list.");
            return CurrentUmbracoPage();
        }

        MemberIdentityUser? user = await _memberManager.GetCurrentMemberAsync();
        if (user is null)
        {
            return RedirectToUmbracoPage(SiteContent.LoginPage);
        }

        // The member is read by alias on purpose: UsualOrderSurfaceController writes
        // these properties with SetValue on IMember, which has no typed model.
        IPublishedContent? member = _memberManager.AsPublishedMember(user);
        var savedDrink = member?.Value<string>("usualDrink");
        IPublishedContent? drink = Guid.TryParse(savedDrink, out Guid drinkKey) ? CurrentPage?.FindDrink(drinkKey) : null;
        if (member is null || drink is null)
        {
            // No usual saved, or its drink has gone from the menu since.
            ModelState.AddModelError(string.Empty, "Save your usual first, then order it here.");
            return CurrentUmbracoPage();
        }

        var notes = member.Value<string>("usualNotes");
        _orderService.Place(new OrderDto
        {
            MemberKey = user.Key,
            MemberName = user.Name ?? user.Email ?? string.Empty,
            MemberEmail = user.Email ?? string.Empty,
            DrinkKey = drinkKey,
            DrinkName = drink.Name(),
            Milk = member.Value<string>("usualMilk") ?? string.Empty,
            Size = member.Value<string>("usualSize") ?? string.Empty,
            ExtraShot = member.Value<bool>("usualExtraShot"),
            AddBake = member.Value<bool>("usualAddBake"),
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes,
            Pickup = model.Pickup,
        });

        TempData["OrderPlaced"] = model.Pickup;
        return RedirectToCurrentUmbracoUrl();
    }
}
