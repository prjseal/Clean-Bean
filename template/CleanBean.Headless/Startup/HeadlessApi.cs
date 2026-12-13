using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using Umbraco.Cms.Core.Composing;

namespace CleanBean.Headless.Startup;

/// <summary>
/// The headless API's own Swagger document, listed at /umbraco/swagger next
/// to Umbraco's own.
/// </summary>
public static class HeadlessApi
{
    /// <summary>The API name the controllers map to, and the name of the Swagger document.</summary>
    public const string DocumentName = "cafe-headless";

    public const string DisplayName = "Café headless API";
}

public class HeadlessApiComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
        => builder.Services.ConfigureOptions<ConfigureHeadlessSwaggerGenOptions>();
}

internal class ConfigureHeadlessSwaggerGenOptions : IConfigureOptions<SwaggerGenOptions>
{
    public void Configure(SwaggerGenOptions options)
        => options.SwaggerDoc(
            HeadlessApi.DocumentName,
            new OpenApiInfo
            {
                Title = HeadlessApi.DisplayName,
                Version = "Latest",
                Description = "Headless endpoints for the menu, search, dictionary items and the contact form",
            });
}
