using CleanBean.Core;
using CleanBean.Core.Composing;
using CleanBean.Membership.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.Common.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.Common.Filters;
using Umbraco.Cms.Web.Website.Controllers;

namespace CleanBean.Membership.Controllers;

/// <summary>
/// Registration: creates an approved stock Member (email as username),
/// assigns the Customers group, signs in, redirects to the dashboard.
/// </summary>
public class MemberRegisterSurfaceController : SurfaceController
{
    private readonly IMemberManager _memberManager;
    private readonly IMemberSignInManager _signInManager;
    private readonly ICoreScopeProvider _scopeProvider;

    public MemberRegisterSurfaceController(
        IUmbracoContextAccessor umbracoContextAccessor,
        IUmbracoDatabaseFactory databaseFactory,
        ServiceContext services,
        AppCaches appCaches,
        IProfilingLogger profilingLogger,
        IPublishedUrlProvider publishedUrlProvider,
        IMemberManager memberManager,
        IMemberSignInManager signInManager,
        ICoreScopeProvider scopeProvider)
        : base(umbracoContextAccessor, databaseFactory, services, appCaches, profilingLogger, publishedUrlProvider)
    {
        _memberManager = memberManager;
        _signInManager = signInManager;
        _scopeProvider = scopeProvider;
    }

    [HttpPost]
    [EnableRateLimiting(CoreComposer.AuthFormsPolicy)]
    [ValidateAntiForgeryToken]
    [ValidateUmbracoFormRouteString]
    public async Task<IActionResult> HandleRegister(RegisterFormModel model)
    {
        if (!model.Terms)
        {
            ModelState.AddModelError("terms", "You need to agree before creating an account.");
        }

        if (!ModelState.IsValid)
        {
            return CurrentUmbracoPage();
        }

        var email = model.Email.Trim();

        using ICoreScope scope = _scopeProvider.CreateCoreScope();

        MemberIdentityUser user = MemberIdentityUser.CreateNew(
            email, email, SiteContent.MemberTypeAlias, isApproved: true, model.Name.Trim());

        IdentityResult created = await _memberManager.CreateAsync(user, model.Password);
        if (!created.Succeeded)
        {
            foreach (IdentityError error in created.Errors)
            {
                if (error.Code is nameof(IdentityErrorDescriber.DuplicateUserName) or nameof(IdentityErrorDescriber.DuplicateEmail))
                {
                    ModelState.AddModelError("Email", "There's already an account with that email address — try logging in instead.");
                }
                else if (error.Code.StartsWith("Password", StringComparison.Ordinal))
                {
                    ModelState.AddModelError("Password", "Password doesn’t meet the requirements below.");
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "Something went wrong creating your account. Please try again.");
                }
            }

            scope.Complete();
            return CurrentUmbracoPage();
        }

        await _memberManager.AddToRolesAsync(user, [SiteContent.CustomersGroup]);
        await _signInManager.SignInAsync(user, isPersistent: false);

        scope.Complete();
        return RedirectToUmbracoPage(SiteContent.DashboardPage);
    }
}
