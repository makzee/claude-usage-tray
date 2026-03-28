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
    /// Default constructor searches common credential locations.
    /// </summary>
    public CredentialService()
        : this(FindClaudeDir())
    {
    }

    private static string FindClaudeDir()
    {
        // Windows native: %USERPROFILE%\.claude
        var windowsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude");
        if (File.Exists(Path.Combine(windowsPath, ".credentials.json")))
            return windowsPath;

        // WSL distros via \\wsl.localhost\ UNC path — scan home directories
        try
        {
            var distros = new[] { "Ubuntu", "Ubuntu-22.04", "Ubuntu-24.04" };
            foreach (var distro in distros)
            {
                var homePath = $@"\\wsl.localhost\{distro}\home";
                if (!Directory.Exists(homePath))
                    continue;

                foreach (var userDir in Directory.GetDirectories(homePath))
                {
                    var candidate = Path.Combine(userDir, ".claude");
                    if (File.Exists(Path.Combine(candidate, ".credentials.json")))
                        return candidate;
                }
            }
        }
        catch
        {
            // UNC access may fail — fall through
        }

        // Fallback to Windows path (will show "not signed in" error)
        return windowsPath;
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
