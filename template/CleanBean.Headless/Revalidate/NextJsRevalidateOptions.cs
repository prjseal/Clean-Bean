using System.ComponentModel.DataAnnotations;

namespace CleanBean.Headless.Revalidate;

/// <summary>Bound to <c>NextJs:Revalidate</c> in appsettings.json. Off unless <see cref="Enabled"/> is set.</summary>
public class NextJsRevalidateOptions
{
    [Required]
    public bool Enabled { get; set; }

    /// <summary>A JSON array of the webhook addresses to call, as one string.</summary>
    public string? WebHookUrls { get; set; }

    /// <summary>The shared secret each request is signed with (HMAC SHA-256, in the x-hub-signature-256 header).</summary>
    public string WebHookSecret { get; set; } = string.Empty;
}
