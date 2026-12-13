using CleanBean.Core.Extensions;
using CleanBean.Core.Models;
using CleanBean.Core.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Mail;
using Umbraco.Cms.Core.Models.Email;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.Common.Filters;
using Umbraco.Cms.Web.Website.Controllers;

namespace CleanBean.Core.Controllers;

/// <summary>
/// The Contact page's "Send a message" form: validates on the server, stores
/// the message in cleanBeanContactSubmission, then emails it to the café.
/// Storing comes first, so a message is never lost if the email can't be sent.
/// </summary>
public class ContactSurfaceController : SurfaceController
{
    private readonly ContactService _contactService;
    private readonly IEmailSender _emailSender;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ContactSurfaceController> _logger;

    public ContactSurfaceController(
        IUmbracoContextAccessor umbracoContextAccessor,
        IUmbracoDatabaseFactory databaseFactory,
        ServiceContext services,
        AppCaches appCaches,
        IProfilingLogger profilingLogger,
        IPublishedUrlProvider publishedUrlProvider,
        ContactService contactService,
        IEmailSender emailSender,
        IConfiguration configuration,
        ILogger<ContactSurfaceController> logger)
        : base(umbracoContextAccessor, databaseFactory, services, appCaches, profilingLogger, publishedUrlProvider)
    {
        _contactService = contactService;
        _emailSender = emailSender;
        _configuration = configuration;
        _logger = logger;
    }

    [HttpPost]
    [EnableRateLimiting(Composing.CoreComposer.ContactFormPolicy)]
    [ValidateAntiForgeryToken]
    [ValidateUmbracoFormRouteString]
    public async Task<IActionResult> HandleContact(ContactFormModel model)
    {
        if (!ModelState.IsValid)
        {
            return CurrentUmbracoPage();
        }

        var name = model.Name.Trim();
        var email = model.Email.Trim();
        var message = model.Message.Trim();

        var submission = _contactService.Add(name, email, message);

        // The café's inbox. Its own setting rather than Site Settings'
        // public email address, which is a made-up example address.
        var to = _configuration["Cafe:ContactForm:To"];
        if (_emailSender.IsEmailConfigured() && !string.IsNullOrWhiteSpace(to))
        {
            try
            {
                var mail = new EmailMessage(
                    from: null,
                    to: [to],
                    cc: null,
                    bcc: null,
                    replyTo: [email],
                    subject: $"Contact form: message from {name}",
                    body: $"{name} <{email}> sent a message through the Contact page:\n\n{message}\n\nReply to this email to answer them.\n\n(Message #{submission.Id}, {submission.CreatedUtc:u})",
                    isBodyHtml: false,
                    attachments: null);
                await _emailSender.SendAsync(mail, "ContactForm");
            }
            catch (Exception ex)
            {
                // Stored already, so the visitor still gets a success message.
                _logger.LogError(ex, "Contact form: message #{Id} was stored but the email to the café failed.", submission.Id);
            }
        }
        else
        {
            _logger.LogWarning(
                "Contact form: message #{Id} stored, but no email was sent (SMTP or Cafe:ContactForm:To is not configured).",
                submission.Id);
        }

        TempData["ContactSent"] = true;
        return RedirectToCurrentUmbracoUrl();
    }
}
