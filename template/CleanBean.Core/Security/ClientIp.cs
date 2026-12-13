using System.Net;
using Microsoft.AspNetCore.Http;

namespace CleanBean.Core.Security;

/// <summary>
/// The visitor's real IP address, for rate limiting.
///
/// By default this is the connection's own address. A site behind Cloudflare
/// sees every visitor arrive from a Cloudflare edge server, shared by
/// everyone routed through it, so it can turn on
/// <c>Cafe:RateLimits:TrustCloudflare</c>. Cloudflare puts the real visitor's
/// address in the <c>CF-Connecting-IP</c> header, and with the setting on that
/// header is believed, but only when the connection really comes from one of
/// Cloudflare's published ranges: anyone can send the header, but only
/// Cloudflare can connect from those addresses. With the setting off (the
/// default) the header is ignored, so it can't be used to dodge the limit.
/// </summary>
public static class ClientIp
{
    public const string CloudflareHeader = "CF-Connecting-IP";

    // Cloudflare's published ranges (https://www.cloudflare.com/ips/,
    // unchanged since 2023). Re-check them now and then: a range missing
    // here only means those visitors share one limit again, never a bypass.
    private static readonly IPNetwork[] CloudflareRanges =
    [
        .. new[]
        {
            "173.245.48.0/20", "103.21.244.0/22", "103.22.200.0/22", "103.31.4.0/22",
            "141.101.64.0/18", "108.162.192.0/18", "190.93.240.0/20", "188.114.96.0/20",
            "197.234.240.0/22", "198.41.128.0/17", "162.158.0.0/15", "104.16.0.0/13",
            "104.24.0.0/14", "172.64.0.0/13", "131.0.72.0/22",
            "2400:cb00::/32", "2606:4700::/32", "2803:f800::/32", "2405:b500::/32",
            "2405:8100::/32", "2a06:98c0::/29", "2c0f:f248::/32",
        }.Select(IPNetwork.Parse),
    ];

    /// <summary>The address to rate-limit this request by.</summary>
    public static string Get(HttpContext context, bool trustCloudflare)
        => Resolve(
            context.Connection.RemoteIpAddress,
            trustCloudflare ? context.Request.Headers[CloudflareHeader].ToString() : null);

    /// <summary>The logic behind <see cref="Get"/>, separate so it can be checked without a request.</summary>
    public static string Resolve(IPAddress? remote, string? cloudflareHeader)
    {
        if (remote is null)
        {
            return "unknown";
        }

        if (remote.IsIPv4MappedToIPv6)
        {
            remote = remote.MapToIPv4();
        }

        if (IsCloudflare(remote)
            && !string.IsNullOrWhiteSpace(cloudflareHeader)
            && IPAddress.TryParse(cloudflareHeader.Trim(), out IPAddress? visitor))
        {
            return (visitor.IsIPv4MappedToIPv6 ? visitor.MapToIPv4() : visitor).ToString();
        }

        return remote.ToString();
    }

    public static bool IsCloudflare(IPAddress address)
        => CloudflareRanges.Any(range => range.Contains(address));
}
