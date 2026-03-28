using System.Net;
using System.Text;
using ClaudeUsageTray.Core.Models;
using ClaudeUsageTray.Core.Services;
using Moq;
using Moq.Protected;

namespace ClaudeUsageTray.Tests;

public class UsageServiceTests
{
    private static HttpClient CreateMockHttpClient(string responseJson, HttpStatusCode status = HttpStatusCode.OK)
    {
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = status,
                Content = new StringContent(responseJson, Encoding.UTF8, "application/json")
            });
        return new HttpClient(handler.Object);
    }

    private const string FullResponse = """
    {
        "five_hour": { "utilization": 8.0, "resets_at": "2026-03-28T03:00:00.060433+00:00" },
        "seven_day": { "utilization": 1.0, "resets_at": "2026-04-03T22:00:00.060451+00:00" },
        "seven_day_oauth_apps": null,
        "seven_day_opus": null,
        "seven_day_sonnet": { "utilization": 2.0, "resets_at": "2026-03-28T23:00:01.060459+00:00" },
        "seven_day_cowork": null,
        "iguana_necktie": null,
        "extra_usage": { "is_enabled": true, "monthly_limit": 5000, "used_credits": 0.0, "utilization": null }
    }
    """;

    [Fact]
    public async Task GetUsageAsync_ParsesNonNullCategories()
    {
        var client = CreateMockHttpClient(FullResponse);
        var service = new UsageService(client, () => "test-token");

        var result = await service.GetUsageAsync();

        Assert.Equal(3, result.Categories.Count);
        Assert.True(result.Categories.ContainsKey("five_hour"));
        Assert.True(result.Categories.ContainsKey("seven_day"));
        Assert.True(result.Categories.ContainsKey("seven_day_sonnet"));
    }

    [Fact]
    public async Task GetUsageAsync_ParsesUtilizationValues()
    {
        var client = CreateMockHttpClient(FullResponse);
        var service = new UsageService(client, () => "test-token");

        var result = await service.GetUsageAsync();

        Assert.Equal(8.0, result.Categories["five_hour"].Utilization);
        Assert.Equal(1.0, result.Categories["seven_day"].Utilization);
        Assert.Equal(2.0, result.Categories["seven_day_sonnet"].Utilization);
    }

    [Fact]
    public async Task GetUsageAsync_ParsesResetTimes()
    {
        var client = CreateMockHttpClient(FullResponse);
        var service = new UsageService(client, () => "test-token");

        var result = await service.GetUsageAsync();

        Assert.Equal(2026, result.Categories["five_hour"].ResetsAt.Year);
        Assert.Equal(3, result.Categories["five_hour"].ResetsAt.Month);
        Assert.Equal(28, result.Categories["five_hour"].ResetsAt.Day);
    }

    [Fact]
    public async Task GetUsageAsync_ExcludesExtraUsage()
    {
        var client = CreateMockHttpClient(FullResponse);
        var service = new UsageService(client, () => "test-token");

        var result = await service.GetUsageAsync();

        Assert.False(result.Categories.ContainsKey("extra_usage"));
    }

    [Fact]
    public async Task GetUsageAsync_ExcludesNullEntries()
    {
        var client = CreateMockHttpClient(FullResponse);
        var service = new UsageService(client, () => "test-token");

        var result = await service.GetUsageAsync();

        Assert.False(result.Categories.ContainsKey("seven_day_opus"));
        Assert.False(result.Categories.ContainsKey("seven_day_oauth_apps"));
        Assert.False(result.Categories.ContainsKey("seven_day_cowork"));
        Assert.False(result.Categories.ContainsKey("iguana_necktie"));
    }

    [Fact]
    public async Task GetUsageAsync_NetworkError_ThrowsHttpRequestException()
    {
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Network error"));
        var client = new HttpClient(handler.Object);
        var service = new UsageService(client, () => "test-token");

        await Assert.ThrowsAsync<HttpRequestException>(() => service.GetUsageAsync());
    }

    [Fact]
    public async Task GetUsageAsync_401_ThrowsHttpRequestException()
    {
        var client = CreateMockHttpClient("{}", HttpStatusCode.Unauthorized);
        var service = new UsageService(client, () => "bad-token");

        await Assert.ThrowsAsync<HttpRequestException>(() => service.GetUsageAsync());
    }

    [Fact]
    public async Task GetUsageAsync_SetsAuthHeader()
    {
        HttpRequestMessage? capturedRequest = null;
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((req, _) => capturedRequest = req)
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("{}", Encoding.UTF8, "application/json")
            });
        var client = new HttpClient(handler.Object);
        var service = new UsageService(client, () => "my-token-123");

        await service.GetUsageAsync();

        Assert.NotNull(capturedRequest);
        Assert.Equal("Bearer", capturedRequest!.Headers.Authorization?.Scheme);
        Assert.Equal("my-token-123", capturedRequest.Headers.Authorization?.Parameter);
    }
}
