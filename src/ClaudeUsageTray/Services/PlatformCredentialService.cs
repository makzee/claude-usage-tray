using System.Runtime.InteropServices;
using ClaudeUsageTray.Core.Services;

namespace ClaudeUsageTray.Services;

public class PlatformCredentialService : CredentialService
{
    public PlatformCredentialService()
        : base(FindClaudeDir())
    {
    }

    private static string FindClaudeDir()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return FindClaudeDirWindows();

        // macOS and Linux: ~/.claude
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return Path.Combine(home, ".claude");
    }

    private static string FindClaudeDirWindows()
    {
        var windowsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude");

        if (File.Exists(Path.Combine(windowsPath, ".credentials.json")))
            return windowsPath;

        // WSL distros via \\wsl.localhost\ UNC path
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

        return windowsPath;
    }
}
