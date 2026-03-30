# Claude Usage Tray

A cross-platform system tray / menu bar app that shows your Claude Code usage limits at a glance. No more navigating to Settings > Usage in the Claude app.

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4) ![Windows](https://img.shields.io/badge/platform-Windows-0078D6) ![macOS](https://img.shields.io/badge/platform-macOS-000000) ![Linux](https://img.shields.io/badge/platform-Linux-FCC624) ![License](https://img.shields.io/badge/license-MIT-green)

## What It Shows

- **Session usage** — your 5-hour utilization percentage with countdown to reset
- **Weekly usage (All Models)** — 7-day utilization with reset day/time
- **Weekly usage (Sonnet)** — Sonnet-specific weekly limit
- **Any other usage categories** your plan includes (auto-detected from the API)

The popup uses color-coded progress bars: green (0-60%), yellow (60-85%), red (85%+).

## How It Works

Click the tray icon (Windows/Linux) or menu bar icon (macOS) to fetch your current usage from Anthropic's OAuth endpoint. Data is fetched on demand only — no background polling, no battery drain.

The app reads your Claude Code OAuth token from `~/.claude/.credentials.json`. On Windows, if you're running Claude Code from WSL, it automatically finds your credentials via the `\\wsl.localhost\` path.

## Requirements

- [.NET 8 Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)
- An active Claude Pro or Max subscription with Claude Code

**Platform support:**
- **Windows** 10 or later
- **macOS** 12 (Monterey) or later
- **Linux** with a system tray (most desktop environments)

## Download

Download the latest release for your platform from the [Releases page](../../releases).

- **Windows:** Extract the zip and run `ClaudeUsageTray.exe`
- **macOS:** Extract and move to Applications (or run directly)
- **Linux:** Extract and run `ClaudeUsageTray`

> **Note:** The app is not code-signed. Windows SmartScreen or macOS Gatekeeper may show a warning on first run. You can verify the source and build it yourself if you prefer.

## Building From Source

```bash
git clone https://github.com/rjeike/claude-usage-tray.git
cd claude-usage-tray
dotnet build
dotnet test
```

To publish a release build for your platform:

```bash
dotnet publish src/ClaudeUsageTray/ -r win-x64 -c Release -o ./publish      # Windows
dotnet publish src/ClaudeUsageTray/ -r osx-arm64 -c Release -o ./publish     # macOS (Apple Silicon)
dotnet publish src/ClaudeUsageTray/ -r osx-x64 -c Release -o ./publish       # macOS (Intel)
dotnet publish src/ClaudeUsageTray/ -r linux-x64 -c Release -o ./publish     # Linux
```

## Project Structure

```
src/
  ClaudeUsageTray.Core/     # Portable .NET 8 library (models, services, ViewModels)
  ClaudeUsageTray/           # Avalonia desktop app (UI, tray icon)
tests/
  ClaudeUsageTray.Tests/     # Unit tests (xUnit)
```

## How Authentication Works

Claude Code stores an OAuth token in `~/.claude/.credentials.json`. This app reads that token to call the same usage endpoint that the Claude web app uses. The token is read fresh on every request, so when Claude Code refreshes it, the tray app picks it up automatically.

You need to have run `claude` at least once to generate the credentials file.

> **Note:** The usage endpoint (`/api/oauth/usage`) is undocumented. It could change without notice, though multiple community tools depend on it.

## Contributing

Contributions are welcome! Some ideas:

- **Auto-start on login** — Startup entry for Windows/macOS/Linux
- **Notifications** — Alert when approaching usage limits
- **macOS .app bundle** — Proper application bundle with code signing

## License

[MIT](LICENSE)
