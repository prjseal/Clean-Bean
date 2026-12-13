using Asp.Versioning;
using CleanBean.Core.Composing;
using CleanBean.Core.Models;
using CleanBean.Core.Services;
using CleanBean.Headless.Startup;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Umbraco.Cms.Api.Common.Attributes;

namespace CleanBean.Headless.Controllers;

[Route("api/v{version:apiVersion}/contact")]
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Contact")]
[Tags("Contact")]
[MapToApi(HeadlessApi.DocumentName)]
[ApiController]
public class ContactApiV1Controller(ContactSubmissionHandler contactSubmissionHandler) : ControllerBase
{
    /// <summary>
    /// Sends a contact message. It is validated, stored and emailed to the café
    /// exactly as the Contact page's own form does it, and shares that form's
    /// rate limit (Cafe:RateLimits:ContactFormPerMinute).
    /// </summary>
    /// <param name="model">The name, email address and message</param>
    /// <returns>True when the message was stored. A 400 lists what is wrong with each field.</returns>
    [HttpPost]
    [Route("postContactForm")]
    [EnableRateLimiting(CoreComposer.ContactFormPolicy)]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> PostContactForm([FromBody] ContactFormModel model)
    {
        // [ApiController] has already returned the 400 for an invalid model.
        await contactSubmissionHandler.SubmitAsync(model.Name, model.Email, model.Message);
        return Ok(true);
    }
}
