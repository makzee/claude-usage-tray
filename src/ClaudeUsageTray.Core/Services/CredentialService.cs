using System.Text.Json;

namespace ClaudeUsageTray.Core.Services;

/// <summary>
/// Reads the Claude OAuth access token from a credentials file.
/// Platform-specific subclasses override FindClaudeDir() to locate the file.
/// </summary>
public class CredentialService
{
    private readonly string _credentialsPath;

    public CredentialService(string claudeDir)
    {
        _credentialsPath = Path.Combine(claudeDir, ".credentials.json");
    }

    public string? GetAccessToken()
    {
        try
        {
            if (!File.Exists(_credentialsPath))
                return null;

            var json = File.ReadAllText(_credentialsPath);
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.TryGetProperty("claudeAiOauth", out var oauth) &&
                oauth.TryGetProperty("accessToken", out var token))
            {
                return token.GetString();
            }

            return null;
        }
        catch
        {
            return null;
        }
    }
}
