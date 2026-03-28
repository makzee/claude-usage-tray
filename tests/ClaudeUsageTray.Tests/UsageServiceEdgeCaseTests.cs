using System.Net;
using System.Text;
using ClaudeUsageTray.Core.Services;
using Moq;
using Moq.Protected;

namespace ClaudeUsageTray.Tests;

public class UsageServiceEdgeCaseTests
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

    [Fact]
    public async Task GetUsageAsync_EmptyResponse_ReturnsEmptyCategories()
    {
        var client = CreateMockHttpClient("{}");
        var service = new UsageService(client, () => "token");

        var result = await service.GetUsageAsync();

        Assert.Empty(result.Categories);
    }

    [Fact]
    public async Task GetUsageAsync_NullTokenProvider_ThrowsUnauthorized()
    {
        var client = CreateMockHttpClient("{}");
        var service = new UsageService(client, () => null);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => service.GetUsageAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, ex.StatusCode);
    }

    [Fact]
    public async Task GetUsageAsync_UnknownFutureCategory_IsIncluded()
    {
        var json = """
        {
            "some_new_category": { "utilization": 50.0, "resets_at": "2026-04-01T00:00:00+00:00" }
        }
        """;
        var client = CreateMockHttpClient(json);
        var service = new UsageService(client, () => "token");

        var result = await service.GetUsageAsync();

        Assert.Single(result.Categories);
        Assert.True(result.Categories.ContainsKey("some_new_category"));
        Assert.Equal(50.0, result.Categories["some_new_category"].Utilization);
    }

    [Fact]
    public async Task GetUsageAsync_CategoryWithInvalidDate_IsSkipped()
    {
        var json = """
        {
            "bad_date": { "utilization": 10.0, "resets_at": "not-a-date" },
            "good_one": { "utilization": 20.0, "resets_at": "2026-04-01T00:00:00+00:00" }
        }
        """;
        var client = CreateMockHttpClient(json);
        var service = new UsageService(client, () => "token");

        var result = await service.GetUsageAsync();

        Assert.Single(result.Categories);
        Assert.True(result.Categories.ContainsKey("good_one"));
    }

    [Fact]
    public async Task GetUsageAsync_CategoryMissingUtilization_IsSkipped()
    {
        var json = """
        {
            "no_util": { "resets_at": "2026-04-01T00:00:00+00:00" },
            "has_util": { "utilization": 5.0, "resets_at": "2026-04-01T00:00:00+00:00" }
        }
        """;
        var client = CreateMockHttpClient(json);
        var service = new UsageService(client, () => "token");

        var result = await service.GetUsageAsync();

        Assert.Single(result.Categories);
        Assert.True(result.Categories.ContainsKey("has_util"));
    }

    [Fact]
    public async Task GetUsageAsync_CategoryWithStringUtilization_IsSkipped()
    {
        var json = """
        {
            "string_util": { "utilization": "high", "resets_at": "2026-04-01T00:00:00+00:00" },
            "number_util": { "utilization": 30.0, "resets_at": "2026-04-01T00:00:00+00:00" }
        }
        """;
        var client = CreateMockHttpClient(json);
        var service = new UsageService(client, () => "token");

        var result = await service.GetUsageAsync();

        Assert.Single(result.Categories);
        Assert.True(result.Categories.ContainsKey("number_util"));
    }

    [Fact]
    public async Task GetUsageAsync_500Error_ThrowsHttpRequestException()
    {
        var client = CreateMockHttpClient("Internal Server Error", HttpStatusCode.InternalServerError);
        var service = new UsageService(client, () => "token");

        await Assert.ThrowsAsync<HttpRequestException>(() => service.GetUsageAsync());
    }
}
