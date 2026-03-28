using ClaudeUsageTray.Core.Services;

namespace ClaudeUsageTray.Tests;

public class CredentialServiceTests : IDisposable
{
    private readonly string _tempDir;

    public CredentialServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"claude-test-{Guid.NewGuid()}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, true);
    }

    [Fact]
    public void GetAccessToken_ValidFile_ReturnsToken()
    {
        var json = """
        {
            "claudeAiOauth": {
                "accessToken": "sk-ant-oat01-test-token-123",
                "refreshToken": "sk-ant-ort01-refresh",
                "expiresAt": 9999999999999
            }
        }
        """;
        File.WriteAllText(Path.Combine(_tempDir, ".credentials.json"), json);

        var service = new CredentialService(_tempDir);
        var token = service.GetAccessToken();

        Assert.Equal("sk-ant-oat01-test-token-123", token);
    }

    [Fact]
    public void GetAccessToken_MissingFile_ReturnsNull()
    {
        var service = new CredentialService(_tempDir);
        var token = service.GetAccessToken();

        Assert.Null(token);
    }

    [Fact]
    public void GetAccessToken_MalformedJson_ReturnsNull()
    {
        File.WriteAllText(Path.Combine(_tempDir, ".credentials.json"), "not json{{{");

        var service = new CredentialService(_tempDir);
        var token = service.GetAccessToken();

        Assert.Null(token);
    }

    [Fact]
    public void GetAccessToken_MissingOAuthSection_ReturnsNull()
    {
        File.WriteAllText(Path.Combine(_tempDir, ".credentials.json"), """{ "other": {} }""");

        var service = new CredentialService(_tempDir);
        var token = service.GetAccessToken();

        Assert.Null(token);
    }
}
