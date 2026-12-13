using CleanBean.Core;
using CleanBean.Core.Composing;
using CleanBean.Membership.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Mail;
using Umbraco.Cms.Core.Models.Email;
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
/// Forgot/reset password. The forgot handler always reports success (no
/// account enumeration); with no SMTP configured IEmailSender silently
/// does nothing, so in Development the reset URL is logged. A live site
/// needs Umbraco:CMS:Global:Smtp before reset emails are sent.
/// Reset tokens use the shared DataProtectionTokenProviderOptions default
/// lifespan (24h), deliberately not reconfigured: it also serves
/// backoffice users.
/// </summary>
public class PasswordResetSurfaceController : SurfaceController
{
    private readonly IMemberManager _memberManager;
    private readonly IEmailSender _emailSender;
    private readonly IHostEnvironment _hostEnvironment;
    private readonly ILogger<PasswordResetSurfaceController> _logger;
    private readonly IOptions<WebRoutingSettings> _webRoutingSettings;

    public PasswordResetSurfaceController(
        IUmbracoContextAccessor umbracoContextAccessor,
        IUmbracoDatabaseFactory databaseFactory,
        ServiceContext services,
        AppCaches appCaches,
        IProfilingLogger profilingLogger,
        IPublishedUrlProvider publishedUrlProvider,
        IMemberManager memberManager,
        IEmailSender emailSender,
        IHostEnvironment hostEnvironment,
        ILogger<PasswordResetSurfaceController> logger,
        IOptions<WebRoutingSettings> webRoutingSettings)
        : base(umbracoContextAccessor, databaseFactory, services, appCaches, profilingLogger, publishedUrlProvider)
    {
        _memberManager = memberManager;
        _emailSender = emailSender;
        _hostEnvironment = hostEnvironment;
        _logger = logger;
        _webRoutingSettings = webRoutingSettings;
    }

    [HttpPost]
    [EnableRateLimiting(CoreComposer.AuthFormsPolicy)]
    [ValidateAntiForgeryToken]
    [ValidateUmbracoFormRouteString]
    public async Task<IActionResult> HandleForgotPassword(ForgotPasswordFormModel model)
    {
        if (!ModelState.IsValid)
        {
            return CurrentUmbracoPage();
        }

        var email = model.Email.Trim();

        MemberIdentityUser? member = await _memberManager.FindByEmailAsync(email);
        if (member is not null)
        {
            var token = await _memberManager.GeneratePasswordResetTokenAsync(member);
            IPublishedContent? resetPage = UmbracoContext.Content?.GetById(SiteContent.ResetPasswordPage);
            if (resetPage is not null)
            {
                // The host of an emailed link must not come from the request: a
                // forged Host header would otherwise send a working reset token
                // to someone else's domain. Umbraco:CMS:WebRouting:UmbracoApplicationUrl
                // is used when it is set; a site without it falls back to the request.
                var applicationUrl = _webRoutingSettings.Value.UmbracoApplicationUrl;
                var pageUrl = string.IsNullOrWhiteSpace(applicationUrl)
                    ? resetPage.Url(mode: UrlMode.Absolute)
                    : applicationUrl.TrimEnd('/') + resetPage.Url(mode: UrlMode.Relative);
                var resetUrl = pageUrl
                    + QueryString.Create([
                        new KeyValuePair<string, string?>("email", email),
                        new KeyValuePair<string, string?>("token", token),
                    ]);

                if (_emailSender.CanSendRequiredEmail())
                {
                    try
                    {
                        var message = new EmailMessage(
                            from: null,
                            to: email,
                            subject: "Reset your password",
                            body: $"Hello,\n\nSomeone asked to reset the password for the account under this address. If that was you, use this link within 24 hours:\n\n{resetUrl}\n\nIf it wasn't you, you can safely ignore this email.",
                            isBodyHtml: false);
                        await _emailSender.SendAsync(message, "PasswordReset");
                    }
                    catch (Exception ex)
                    {
                        // A failed send must look the same as an unknown address,
                        // or the 500 tells a stranger who has an account.
                        _logger.LogError(ex, "Password reset: the email could not be sent.");
                    }
                }
                else if (_hostEnvironment.IsDevelopment())
                {
                    _logger.LogInformation("No SMTP configured. Password reset URL for {Email}: {ResetUrl}", email, resetUrl);
                }
            }
        }

        // Always the same outcome whether or not the account exists.
        TempData["ForgotPasswordSentTo"] = email;
        return RedirectToCurrentUmbracoUrl();
    }

    [HttpPost]
    [EnableRateLimiting(CoreComposer.AuthFormsPolicy)]
    [ValidateAntiForgeryToken]
    [ValidateUmbracoFormRouteString]
    public async Task<IActionResult> HandleResetPassword(ResetPasswordFormModel model)
    {
        const string InvalidLinkCopy = "That reset link is no longer valid. Request a new one from the forgot password page.";

        if (string.IsNullOrWhiteSpace(model.Email) || string.IsNullOrWhiteSpace(model.Token))
        {
            ModelState.AddModelError(string.Empty, InvalidLinkCopy);
        }

        if (!ModelState.IsValid)
        {
            return CurrentUmbracoPage();
        }

        MemberIdentityUser? member = await _memberManager.FindByEmailAsync(model.Email.Trim());
        if (member is not null)
        {
            IdentityResult result = await _memberManager.ResetPasswordAsync(member, model.Token, model.Password);
            if (result.Succeeded)
            {
                TempData["ResetPasswordSuccess"] = true;
                return RedirectToCurrentUmbracoUrl();
            }
        }

        ModelState.AddModelError(string.Empty, InvalidLinkCopy);
        return CurrentUmbracoPage();
    }
}
