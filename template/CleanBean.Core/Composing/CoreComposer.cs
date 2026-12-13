using System.Threading.RateLimiting;
using CleanBean.Core.Routing;
using CleanBean.Core.Security;
using CleanBean.Core.Services;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Web.Common.ApplicationBuilder;
using Umbraco.Extensions;
using UmbracoConstants = Umbraco.Cms.Core.Constants;

namespace CleanBean.Core.Composing;

/// <summary>
/// Registers everything in this project. Nothing a package install needs may
/// live only in the host site's Program.cs or appsettings.json, so the
/// services, the request pipeline additions and the settings the site relies on
/// are all set up here.
/// </summary>
public class CoreComposer : IComposer
{
    /// <summary>Rate limiter policy for the contact form.</summary>
    public const string ContactFormPolicy = "contact-form";

    /// <summary>Rate limiter policy shared by register, log in, forgot and reset password.</summary>
    public const string AuthFormsPolicy = "auth-forms";

    public void Compose(IUmbracoBuilder builder)
    {
        // The services over the café's own tables (contact, orders, messages),
        // and the cleanup of a member's orders and messages when their member
        // record is deleted.
        builder.Services.AddSingleton<ContactService>();
        builder.Services.AddScoped<ContactSubmissionHandler>();
        builder.Services.AddSingleton<OrderService>();
        builder.Services.AddSingleton<MessageService>();
        builder.AddNotificationHandler<MemberDeletedNotification, DeleteMemberCafeDataHandler>();

        builder.Services.AddScoped<ISiteSearchService, SiteSearchService>();

        // Index the text of Library blocks on the pages that use them, so the
        // site search finds a page by the text of a reusable block. Umbraco
        // leaves this off by default. A site that sets
        // Umbraco:CMS:Indexing:IndexExternalBlockElements itself keeps its value.
        if (builder.Config.GetSection($"{UmbracoConstants.Configuration.ConfigIndexing}:{nameof(IndexingSettings.IndexExternalBlockElements)}").Exists() is false)
        {
            builder.Services.Configure<IndexingSettings>(settings => settings.IndexExternalBlockElements = true);
        }

        // Serve the Page Not Found page for missing URLs, after any page
        // configured in Umbraco:CMS:Content:Error404Collection.
        builder.SetContentLastChanceFinder(serviceProvider => ActivatorUtilities.CreateInstance<NotFoundPageLastChanceFinder>(
            serviceProvider,
            ActivatorUtilities.CreateInstance<ContentFinderByConfigured404>(serviceProvider)));

        // Don't advertise the web server (the backoffice Health Check "headers
        // revealing information" warning). This covers Kestrel; IIS adds its
        // own Server header, which only IIS configuration can remove.
        builder.Services.Configure<KestrelServerOptions>(options => options.AddServerHeader = false);

        // HSTS starts at a deliberately short max-age. Raise it (and consider
        // includeSubDomains) once the site is known to be stable on HTTPS.
        builder.Services.AddHsts(options => options.MaxAge = TimeSpan.FromHours(1));

        AddRateLimiter(builder);

        builder.Services.Configure<UmbracoPipelineOptions>(options =>
            options.AddFilter(new SitePipelineFilter(builder.Config)));
    }

    // IP-scoped rate limiting for the member form POSTs (register, log in,
    // forgot and reset password) and the contact form. Log in also has account
    // lockout; this adds cover against mass registration and email flooding.
    // The limits per minute come from Cafe:RateLimits, so they can be changed
    // without a code change.
    private static void AddRateLimiter(IUmbracoBuilder builder)
    {
        int authFormsPerMinute = builder.Config.GetValue("Cafe:RateLimits:AuthFormsPerMinute", 5);
        int contactFormPerMinute = builder.Config.GetValue("Cafe:RateLimits:ContactFormPerMinute", 5);
        bool trustCloudflare = builder.Config.GetValue("Cafe:RateLimits:TrustCloudflare", false);

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
                return new ValueTask(context.HttpContext.Response.WriteAsync(
                    "Too many attempts from this connection. Please wait a minute and try again."));
            };

            // The contact form has its own bucket, so a burst of contact
            // messages can't lock someone out of logging in.
            options.AddPolicy(ContactFormPolicy, context => PerMinute(ClientIp.Get(context, trustCloudflare), contactFormPerMinute));
            options.AddPolicy(AuthFormsPolicy, context => PerMinute(ClientIp.Get(context, trustCloudflare), authFormsPerMinute));
        });
    }

    private static RateLimitPartition<string> PerMinute(string partitionKey, int permitLimit)
        => RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            });
}

public class DeleteMemberCafeDataHandler : INotificationHandler<MemberDeletedNotification>
{
    private readonly OrderService _orderService;
    private readonly MessageService _messageService;
    private readonly ILogger<DeleteMemberCafeDataHandler> _logger;

    public DeleteMemberCafeDataHandler(OrderService orderService, MessageService messageService, ILogger<DeleteMemberCafeDataHandler> logger)
    {
        _orderService = orderService;
        _messageService = messageService;
        _logger = logger;
    }

    public void Handle(MemberDeletedNotification notification)
    {
        foreach (IMember member in notification.DeletedEntities)
        {
            int orders = _orderService.DeleteForMember(member.Key);
            int messages = _messageService.DeleteForMember(member.Key);
            _logger.LogInformation(
                "Member {MemberKey} deleted: removed {Orders} orders and {Messages} messages.", member.Key, orders, messages);
        }
    }
}
