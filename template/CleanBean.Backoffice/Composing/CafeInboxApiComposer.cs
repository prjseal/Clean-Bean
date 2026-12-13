using CleanBean.Backoffice.Controllers;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using Umbraco.Cms.Api.Management.OpenApi;
using Umbraco.Cms.Core.Composing;

namespace CleanBean.Backoffice.Composing;

/// <summary>
/// Gives the staff inbox API its own Swagger document (listed at
/// /umbraco/swagger as "Café Inbox API"), authenticated like the rest of the
/// backoffice.
/// </summary>
public class CafeInboxApiComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
        => builder.Services.ConfigureOptions<ConfigureCafeInboxSwaggerGenOptions>();
}

internal class ConfigureCafeInboxSwaggerGenOptions : IConfigureOptions<SwaggerGenOptions>
{
    public void Configure(SwaggerGenOptions options)
    {
        options.SwaggerDoc(CafeInboxController.ApiName, new OpenApiInfo { Title = "Café Inbox API", Version = "1.0" });
        options.OperationFilter<CafeInboxSecurityRequirementsOperationFilter>();
    }
}

internal class CafeInboxSecurityRequirementsOperationFilter : BackOfficeSecurityRequirementsOperationFilterBase
{
    protected override string ApiName => CafeInboxController.ApiName;
}
