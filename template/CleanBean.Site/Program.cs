using CleanBean.Site.Composing;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

#if DEBUG
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
#endif

// Outside Development, static web assets (the Café section's files in
// CleanBean.Backoffice) are only found when run from a published folder.
// This makes "dotnet run -c Release" find them too.
builder.WebHost.UseStaticWebAssets();

builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
    .AddComposers()
    .Build();

WebApplication app = builder.Build();

await app.BootUmbracoAsync();

// Provision the backoffice API client before the site accepts requests, so
// the first token request from tools/build-packages.sh doesn't race startup.
await ApiClientSetup.EnsureAsync(app.Services);

// The branded 500 page, the security headers and the rate limiter are added
// by CleanBean.Core as an Umbraco pipeline filter (SitePipelineFilter), so
// nothing needs to be added here.
app.UseUmbraco()
    .WithMiddleware(u =>
    {
        u.UseBackOffice();
        u.UseWebsite();
    })
    .WithEndpoints(u =>
    {
        u.UseBackOfficeEndpoints();
        u.UseWebsiteEndpoints();
    });

await app.RunAsync();
