# Claude Usage Tray

A Windows system tray app that shows your Claude Code usage limits at a glance. No more navigating to Settings > Usage in the Claude app.

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4) ![Windows](https://img.shields.io/badge/platform-Windows-0078D6) ![License](https://img.shields.io/badge/license-MIT-green)

## What It Shows

- **Session usage** — your 5-hour utilization percentage with countdown to reset
- **Weekly usage (All Models)** — 7-day utilization with reset day/time
- **Weekly usage (Sonnet)** — Sonnet-specific weekly limit
- **Any other usage categories** your plan includes (auto-detected from the API)

The popup uses color-coded progress bars: green (0-60%), yellow (60-85%), red (85%+).

## How It Works

Click the tray icon to fetch your current usage from Anthropic's OAuth endpoint. Data is fetched on demand only — no background polling, no battery drain.

The app reads your Claude Code OAuth token from `~/.claude/.credentials.json`. If you're running Claude Code from WSL, it automatically finds your credentials via the `\\wsl.localhost\` path.

## Requirements

- Windows 10 or later
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) (download the "Desktop Runtime" installer for x64)
- An active Claude Pro or Max subscription with Claude Code

## Download

Download the latest release from the [Releases page](../../releases).

Extract the zip and run `ClaudeUsageTray.exe`.

> **Note:** The app is not code-signed, so Windows SmartScreen may show a warning on first run. Click "More info" then "Run anyway." You can verify the source and build it yourself if you prefer.

## Building From Source

```bash
git clone https://github.com/rjeike/claude-usage-tray.git
cd claude-usage-tray
dotnet build
dotnet test
```

To publish a release build:

```bash
dotnet publish src/ClaudeUsageTray/ -f net8.0-windows10.0.19041 -c Release -o ./publish
```

## Project Structure

```
src/
  ClaudeUsageTray.Core/     # Portable .NET 8 library (models, services)
  ClaudeUsageTray/           # WPF app (Windows UI, tray icon)
tests/
  ClaudeUsageTray.Tests/     # Unit tests (xUnit)
```

The Core library is platform-independent, designed for reuse by a future macOS client.

## How Authentication Works

Claude Code stores an OAuth token in `~/.claude/.credentials.json`. This app reads that token to call the same usage endpoint that the Claude web app uses. The token is read fresh on every request, so when Claude Code refreshes it, the tray app picks it up automatically.

You need to have run `claude` at least once to generate the credentials file.

> **Note:** The usage endpoint (`/api/oauth/usage`) is undocumented. It could change without notice, though multiple community tools depend on it.

## Contributing

Contributions are welcome! Some ideas:

- **macOS support** — The Core library is ready. A Mac client would need a menu bar UI and a credential service that reads from macOS Keychain (or `~/.claude/.credentials.json`).
- **Auto-start on login** — Add a Windows startup registry entry
- **Notifications** — Alert when approaching usage limits

## License

[MIT](LICENSE)
