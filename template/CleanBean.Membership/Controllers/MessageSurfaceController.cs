using CleanBean.Core;
using CleanBean.Core.Composing;
using CleanBean.Membership.Models;
using CleanBean.Core.Services;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.Common.Filters;
using Umbraco.Cms.Web.Website.Controllers;

namespace CleanBean.Membership.Controllers;

/// <summary>The Messages page's compose box: adds a message to the member's own thread.</summary>
public class MessageSurfaceController : SurfaceController
{
    private readonly IMemberManager _memberManager;
    private readonly MessageService _messageService;

    public MessageSurfaceController(
        IUmbracoContextAccessor umbracoContextAccessor,
        IUmbracoDatabaseFactory databaseFactory,
        ServiceContext services,
        AppCaches appCaches,
        IProfilingLogger profilingLogger,
        IPublishedUrlProvider publishedUrlProvider,
        IMemberManager memberManager,
        MessageService messageService)
        : base(umbracoContextAccessor, databaseFactory, services, appCaches, profilingLogger, publishedUrlProvider)
    {
        _memberManager = memberManager;
        _messageService = messageService;
    }

    [UmbracoMemberAuthorize("", SiteContent.CustomersGroup, "")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ValidateUmbracoFormRouteString]
    public async Task<IActionResult> HandleSendMessage(MessageFormModel model)
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(model.Message))
        {
            return CurrentUmbracoPage();
        }

        MemberIdentityUser? user = await _memberManager.GetCurrentMemberAsync();
        if (user is null)
        {
            return RedirectToUmbracoPage(SiteContent.LoginPage);
        }

        // The member key comes from the signed-in member, never the form, so
        // nobody can post into someone else's thread.
        _messageService.SendFromMember(user.Key, model.Message.Trim());
        TempData["MessageSent"] = true;
        return RedirectToCurrentUmbracoUrl();
    }
}
