using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using ClaudeUsageTray.Models;

namespace ClaudeUsageTray.Services;

public class UsageService : IUsageService
{
    private static readonly Uri UsageEndpoint = new("https://api.anthropic.com/api/oauth/usage");

    private static readonly HashSet<string> ExcludedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "extra_usage"
    };

    private readonly HttpClient _httpClient;
    private readonly Func<string?> _tokenProvider;

    public UsageService(HttpClient httpClient, CredentialService credentialService)
    {
        _httpClient = httpClient;
        _tokenProvider = credentialService.GetAccessToken;
    }

    /// <summary>
    /// Test constructor — uses a fixed token.
    /// </summary>
    public UsageService(HttpClient httpClient, string accessToken)
    {
        _httpClient = httpClient;
        _tokenProvider = () => accessToken;
    }

    public async Task<UsageResponse> GetUsageAsync()
    {
        var accessToken = _tokenProvider()
            ?? throw new HttpRequestException("No credentials found", null, System.Net.HttpStatusCode.Unauthorized);

        using var request = new HttpRequestMessage(HttpMethod.Get, UsageEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Add("anthropic-beta", "oauth-2025-04-20");

        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);

        var categories = new Dictionary<string, UsageCategory>();

        foreach (var prop in doc.RootElement.EnumerateObject())
        {
            if (ExcludedKeys.Contains(prop.Name))
                continue;

            if (prop.Value.ValueKind != JsonValueKind.Object)
                continue;

            if (!prop.Value.TryGetProperty("utilization", out var utilProp) ||
                utilProp.ValueKind != JsonValueKind.Number)
                continue;

            if (!prop.Value.TryGetProperty("resets_at", out var resetsProp) ||
                resetsProp.ValueKind != JsonValueKind.String)
                continue;

            if (!DateTimeOffset.TryParse(resetsProp.GetString(), out var resetsAt))
                continue;

            categories[prop.Name] = new UsageCategory
            {
                Utilization = utilProp.GetDouble(),
                ResetsAt = resetsAt
            };
        }

        return new UsageResponse { Categories = categories };
    }
}
