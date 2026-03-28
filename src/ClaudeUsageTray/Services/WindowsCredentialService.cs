using System.IO;
using ClaudeUsageTray.Core.Services;

namespace ClaudeUsageTray.Services;

/// <summary>
/// Windows-specific credential discovery. Checks the Windows user profile
/// and WSL distro home directories for Claude credentials.
/// </summary>
public class WindowsCredentialService : CredentialService
{
    public WindowsCredentialService()
        : base(FindClaudeDir())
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
            var wslRoot = @"\\wsl.localhost";
            if (!Directory.Exists(wslRoot))
                return windowsPath;

            foreach (var distroDir in Directory.GetDirectories(wslRoot))
            {
                var homePath = Path.Combine(distroDir, "home");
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
}
