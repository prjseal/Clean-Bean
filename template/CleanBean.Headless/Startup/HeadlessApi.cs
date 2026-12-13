using Microsoft.AspNetCore.Mvc.Controllers;
using Umbraco.Cms.Api.Common.Attributes;
using Umbraco.Cms.Api.Common.DependencyInjection;
using Umbraco.Cms.Core.Composing;

namespace CleanBean.Headless.Startup;

/// <summary>
/// The headless API's own OpenAPI document, listed in the backoffice's API
/// docs (/umbraco/openapi) next to Umbraco's own.
/// </summary>
public static class HeadlessApi
{
    /// <summary>The API name the controllers map to, and the name of the OpenAPI document.</summary>
    public const string DocumentName = "cafe-headless";

    public const string DisplayName = "Café headless API";
}

public class HeadlessApiComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.AddOpenApi(HeadlessApi.DocumentName, options =>
        {
            options.ShouldInclude = apiDescription =>
                apiDescription.ActionDescriptor is ControllerActionDescriptor controllerActionDescriptor
                && controllerActionDescriptor.EndpointMetadata
                    .OfType<MapToApiAttribute>()
                    .Any(attribute => attribute.ApiName == HeadlessApi.DocumentName);

            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info.Title = HeadlessApi.DisplayName;
                document.Info.Version = "Latest";
                document.Info.Description = "Headless endpoints for the menu, search, dictionary items and the contact form";
                return Task.CompletedTask;
            });
        });

        builder.Services.AddOpenApiDocumentToUi(HeadlessApi.DocumentName, HeadlessApi.DisplayName);
    }
}
