using CleanBean.Core.Composing;
using CleanBean.Core.Models;
using CleanBean.Core.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.Common.Filters;
using Umbraco.Cms.Web.Website.Controllers;

namespace CleanBean.Core.Controllers;

/// <summary>
/// The Contact page's "Send a message" form: validates on the server, then
/// hands the message to <see cref="ContactSubmissionHandler"/>, which stores it
/// and emails it to the café.
/// </summary>
public class ContactSurfaceController : SurfaceController
{
    private readonly ContactSubmissionHandler _contactSubmissionHandler;

    public ContactSurfaceController(
        IUmbracoContextAccessor umbracoContextAccessor,
        IUmbracoDatabaseFactory databaseFactory,
        ServiceContext services,
        AppCaches appCaches,
        IProfilingLogger profilingLogger,
        IPublishedUrlProvider publishedUrlProvider,
        ContactSubmissionHandler contactSubmissionHandler)
        : base(umbracoContextAccessor, databaseFactory, services, appCaches, profilingLogger, publishedUrlProvider)
    {
        _contactSubmissionHandler = contactSubmissionHandler;
    }

    [HttpPost]
    [EnableRateLimiting(CoreComposer.ContactFormPolicy)]
    [ValidateAntiForgeryToken]
    [ValidateUmbracoFormRouteString]
    public async Task<IActionResult> HandleContact(ContactFormModel model)
    {
        if (!ModelState.IsValid)
        {
            return CurrentUmbracoPage();
        }

        await _contactSubmissionHandler.SubmitAsync(model.Name, model.Email, model.Message);

        TempData["ContactSent"] = true;
        return RedirectToCurrentUmbracoUrl();
    }
}
