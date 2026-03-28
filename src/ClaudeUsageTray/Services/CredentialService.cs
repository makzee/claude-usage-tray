using System;
using System.IO;
using System.Text.Json;

namespace ClaudeUsageTray.Services;

public class CredentialService
{
    private readonly string _credentialsPath;

    public CredentialService(string claudeDir)
    {
        _credentialsPath = Path.Combine(claudeDir, ".credentials.json");
    }

    /// <summary>
    /// Default constructor reads from ~/.claude/
    /// </summary>
    public CredentialService()
        : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude"))
    {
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
