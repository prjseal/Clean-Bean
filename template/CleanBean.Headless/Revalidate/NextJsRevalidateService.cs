using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace CleanBean.Headless.Revalidate;

/// <summary>
/// Tells a Next.js front end which cached data to throw away, by posting a
/// small signed JSON message to each configured webhook.
/// </summary>
public class NextJsRevalidateService
{
    public const string HttpClientName = "Cafe.Headless.NextJsRevalidate";

    private readonly NextJsRevalidateOptions _config;
    private readonly ILogger<NextJsRevalidateService> _logger;
    private readonly IHttpClientFactory _httpClientFactory;

    public NextJsRevalidateService(
        IOptions<NextJsRevalidateOptions> options,
        ILogger<NextJsRevalidateService> logger,
        IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
        _config = options.Value;
        _logger = logger;
    }

    public Task ForNavigation() => Send(new { updateNavigation = true });

    public Task ForMenu() => Send(new { updateMenu = true });

    public Task ForContent(string path) => Send(new { contentPath = path });

    public Task ForLocalisation() => Send(new { updateLocalisation = true });

    public Task IsUnpublished() => Send(new { isUnpublished = true });

    public Task IsDeleted() => Send(new { isDeleted = true });

    public Task IsTrashed() => Send(new { isTrashed = true });

    public async Task Send(object payload)
    {
        if (string.IsNullOrWhiteSpace(_config.WebHookUrls))
        {
            return;
        }

        string[] urls = JsonSerializer.Deserialize<string[]>(_config.WebHookUrls) ?? [];
        string json = JsonSerializer.Serialize(payload);
        string signature = CreateSignature(json, _config.WebHookSecret);

        using HttpClient client = _httpClientFactory.CreateClient(HttpClientName);
        foreach (string url in urls)
        {
            // A front end that is down must never stop an editor publishing,
            // so a failed call is logged and the next address is tried.
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json"),
                };
                request.Headers.Add("x-hub-signature-256", signature);

                using HttpResponseMessage response = await client.SendAsync(request);
                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Sent the Next.js revalidate message to {Url}", url);
                }
                else
                {
                    _logger.LogError("The Next.js revalidate message to {Url} failed with status {StatusCode}", url, (int)response.StatusCode);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "The Next.js revalidate message to {Url} could not be sent. Is the headless site running?", url);
            }
        }
    }

    private static string CreateSignature(string payload, string secret)
    {
        byte[] hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(payload));
        return "sha256=" + Convert.ToHexStringLower(hash);
    }
}
