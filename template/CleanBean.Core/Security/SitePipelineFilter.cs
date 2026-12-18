using Umbraco.Cms.Web.Common.ApplicationBuilder;

namespace CleanBean.Core.Security;

/// <summary>
/// The site's request pipeline additions, as an Umbraco pipeline filter, so a
/// package install gets it with no edits to the host site's Program.cs: the
/// branded 500 page, HSTS and the HTTPS redirect, the security response
/// headers, and the rate limiter. Registered by
/// <see cref="Composing.CoreComposer"/>.
/// </summary>
/// <remarks>
/// Each part can be switched off under <c>Cafe:Security</c> in appsettings.json:
/// <c>ErrorPage</c>, <c>HttpsRedirection</c> and <c>Headers</c> (all booleans).
/// </remarks>
public sealed class SitePipelineFilter : UmbracoPipelineFilter
{
    public const string FilterName = "Cafe.SitePipeline";

    // The branded 500 page, fully self-contained: no Umbraco routing, content
    // or cache and no wwwroot assets (any of them may be exactly what failed),
    // inline styles only, brand hex values hardcoded (paper #f2efe6, ink
    // #17203f, accent-text #962c41, body-muted #3a4360).
    private const string ErrorPageHtml = """
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Something went wrong</title>
<meta name="robots" content="noindex">
</head>
<body style="margin:0;background:#f2efe6;color:#17203f;font-family:'Hanken Grotesk',system-ui,-apple-system,'Segoe UI',sans-serif;min-height:100vh;display:flex;align-items:center;justify-content:center;">
<main style="max-width:480px;padding:48px 32px;text-align:center;">
  <svg xmlns="http://www.w3.org/2000/svg" viewBox="-8 -8 216 136" width="64" height="40" aria-hidden="true" style="display:block;margin:0 auto 24px;">
    <rect x="0" y="0" width="150" height="26" rx="3" fill="#17203f"/>
    <rect x="8" y="30" width="134" height="26" rx="3" fill="#17203f"/>
    <rect x="16" y="60" width="118" height="26" rx="3" fill="#e29caa"/>
    <rect x="24" y="90" width="102" height="30" rx="3" fill="#17203f"/>
    <path d="M150 46 C 195 46, 195 90, 150 90" stroke="#17203f" stroke-width="10" fill="none" stroke-linecap="round"/>
  </svg>
  <h1 style="margin:0 0 16px;font-weight:800;font-size:32px;letter-spacing:-.01em;">Something went wrong.</h1>
  <p style="margin:0;font-size:16px;line-height:1.6;color:#3a4360;">Sorry, the site hit an unexpected error. Please try again in a moment, or head back to <a href="/" style="color:#962c41;">the home page</a>.</p>
</main>
</body>
</html>
""";

    public SitePipelineFilter(IConfiguration configuration)
        : base(FilterName)
    {
        // Umbraco only honours Umbraco:CMS:Hosting:Debug for boot failures. With
        // debug off, an unhandled request exception would render as an empty
        // 500 body, so that is when the branded page takes over.
        bool debugMode = configuration.GetValue<bool>("Umbraco:CMS:Hosting:Debug");
        bool useHttps = configuration.GetValue<bool>("Umbraco:CMS:Global:UseHttps");
        bool errorPage = configuration.GetValue("Cafe:Security:ErrorPage", true);
        bool httpsRedirection = configuration.GetValue("Cafe:Security:HttpsRedirection", useHttps);
        bool headers = configuration.GetValue("Cafe:Security:Headers", true);

        PrePipeline = app =>
        {
            if (debugMode is false)
            {
                if (errorPage)
                {
                    app.UseExceptionHandler(errorApp => errorApp.Run(WriteErrorPageAsync));
                }

                // Umbraco:CMS:Global:UseHttps gives secure cookies and the
                // backoffice policy, but not HSTS and not a redirect. Only a
                // site that says it is on HTTPS gets them from here.
                if (httpsRedirection)
                {
                    app.UseHsts();
                    app.UseHttpsRedirection();
                }
            }

            if (headers)
            {
                app.Use(AddSecurityHeadersAsync);
            }
        };

        // After routing, which [EnableRateLimiting] on the form actions needs.
        PostRouting = app => app.UseRateLimiter();
    }

    private static async Task WriteErrorPageAsync(HttpContext context)
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.Headers.CacheControl = "no-store";
        // The exception handler clears response headers set earlier in the
        // pipeline, so the two cheap protections are re-applied here (the
        // page's inline styles rule out re-sending the CSP pair).
        context.Response.Headers.XContentTypeOptions = "nosniff";
        context.Response.Headers.XFrameOptions = "DENY";
        await context.Response.WriteAsync(ErrorPageHtml);
    }

    // Security response headers for the front end. The backoffice manages its
    // own headers, so /umbraco is left alone. The full CSP ships Report-Only;
    // clickjacking protection is enforced through X-Frame-Options plus a
    // minimal enforced frame-ancestors CSP, which no page resource depends on.
    // Framing is allowed for the same origin only, because Umbraco's preview
    // shows the page in a same-origin iframe.
    private static Task AddSecurityHeadersAsync(HttpContext context, RequestDelegate next)
    {
        // OnStarting, not written straight away: a downstream Response.Clear()
        // (Umbraco's own fallback 404 page does one) would drop headers set
        // before next().
        context.Response.OnStarting(() =>
        {
            if (context.Request.Path.StartsWithSegments("/umbraco") is false)
            {
                IHeaderDictionary headers = context.Response.Headers;
                headers.XContentTypeOptions = "nosniff";
                headers.XFrameOptions = "SAMEORIGIN";
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
                headers.ContentSecurityPolicy = "frame-ancestors 'self'";
                // All JS, CSS and fonts are self-hosted; the branded 500 page
                // uses inline style attributes, hence 'unsafe-inline' for
                // style-src; the Leaflet map loads OpenStreetMap raster tiles.
                headers.ContentSecurityPolicyReportOnly =
                    "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; "
                    + "img-src 'self' data: https://*.tile.openstreetmap.org; font-src 'self'; "
                    + "connect-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; "
                    + "frame-ancestors 'self'";
            }

            return Task.CompletedTask;
        });

        return next(context);
    }
}
