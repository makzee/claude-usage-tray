# Claude Usage Tray — Design Spec

**Date:** 2026-03-27
**Status:** Approved

## Purpose

A Windows system tray app that shows Claude Code CLI usage limits (5-hour session and weekly caps) on demand. Eliminates the need to navigate through the Claude web app to check usage. Data is fetched only when the user requests it — no background polling.

## Architecture

Single .NET 8 WPF process with three components:

```
System Tray Icon (H.NotifyIcon.Wpf)
  │
  ├── Left-click: toggle popup
  └── Right-click menu: Show Usage / Quit
          │
  Borderless Popup Window (WPF, dark theme)
  │  - Session usage % + reset countdown
  │  - Weekly (All Models) usage % + reset day/time
  │  - Weekly (Sonnet) usage % + reset day/time
  │  - Last Updated timestamp + Refresh button
  │
  Usage Service
     - Reads OAuth token from ~/.claude/.credentials.json
     - Calls GET https://api.anthropic.com/api/oauth/usage
     - On-demand only (no polling)
```

### Components

**System Tray Icon (H.NotifyIcon.Wpf)**
- No hover/tooltip functionality (avoids showing stale data)
- Left-click: toggle popup visibility; fetches fresh data when showing
- Right-click menu: "Show Usage" (same as left-click), "Quit"
- Static icon (Claude-themed)

**Borderless Popup Window (WPF)**
- Appears positioned near the tray icon (above taskbar)
- Dark theme matching StockTracker aesthetic
- Dismisses on: click outside, Escape key, or left-click tray icon again
- Layout:

```
  Session:  ████████░░  80%
  Resets in 2h 14m

  Weekly (All): ████░░░  57%
  Resets Tue 5:00 PM

  Weekly (Sonnet): ██░░░  30%
  Resets Tue 5:00 PM

  Updated 2 minutes ago [Refresh]
```

- Progress bars color-coded: green (0-60%), yellow (60-85%), red (85-100%)
- "Updating..." text replaces the "Updated X ago" line during fetch
- Adapts to whatever usage categories the API returns (handles plan changes)

**Usage Service**
- Reads OAuth token from `~/.claude/.credentials.json`
- Calls `GET https://api.anthropic.com/api/oauth/usage` with Bearer token and `anthropic-beta: oauth-2025-04-20` header
- Returns deserialized usage data with utilization percentages and reset timestamps
- Note: the endpoint is undocumented and its exact response shape will be confirmed during implementation

## Data Source

**Endpoint:** `GET https://api.anthropic.com/api/oauth/usage`

**Authentication:** OAuth Bearer token from `~/.claude/.credentials.json`

**Headers:**
- `Authorization: Bearer <oauth_access_token>`
- `anthropic-beta: oauth-2025-04-20`
- `Content-Type: application/json`

**Expected response (to be confirmed):**
```json
{
  "five_hour": {
    "utilization": 42,
    "resets_at": "2026-03-27T18:30:00Z"
  },
  "seven_day": {
    "utilization": 67,
    "resets_at": "2026-04-01T00:00:00Z"
  }
}
```

The exact shape may include additional categories (e.g., Sonnet-specific weekly limits). The app will render whatever categories are returned rather than hardcoding specific fields.

## Project Structure

```
claude-usage-tray/
├── src/
│   └── ClaudeUsageTray/
│       ├── ClaudeUsageTray.csproj
│       ├── App.xaml / App.xaml.cs
│       ├── AssemblyInfo.cs
│       ├── Models/
│       │   ├── UsageData.cs
│       │   └── Credentials.cs
│       ├── Services/
│       │   ├── IUsageService.cs
│       │   ├── UsageService.cs
│       │   └── CredentialService.cs
│       ├── ViewModels/
│       │   ├── ViewModelBase.cs
│       │   └── UsageViewModel.cs
│       ├── Views/
│       │   └── UsagePopup.xaml / UsagePopup.xaml.cs
│       ├── Converters/
│       │   └── UtilizationColorConverter.cs
│       ├── Resources/
│       │   └── DarkTheme.xaml
│       └── Assets/
│           └── icon.ico
├── tests/
│   └── ClaudeUsageTray.Tests/
│       └── ClaudeUsageTray.Tests.csproj
└── ClaudeUsageTray.slnx
```

## Behavior

- **App startup:** Icon appears in system tray. No API call until user interacts.
- **Left-click or "Show Usage":** If popup is hidden, fetch data then show popup positioned above tray icon. If popup is visible, hide it.
- **Refresh button:** Re-fetches data and updates popup in place.
- **Dismiss:** Click outside popup, press Escape, or left-click tray icon again.
- **Quit:** Exits the process.

## Error Handling

- **Credentials missing:** Popup shows "Not signed in to Claude Code. Run `claude` to authenticate."
- **Credentials expired/invalid:** Same message with note to re-authenticate.
- **Network error:** Show last successful data (if any) with "Update failed — showing stale data" indicator. If no cached data, show "Unable to reach Anthropic."
- **Unexpected API response shape:** Log warning, display whatever fields are parseable, show "Partial data" indicator for missing fields.

## Testing Strategy

- **Unit tests:** UsageService — mock HttpClient, verify deserialization, error handling, and edge cases. CredentialService — verify token extraction from JSON, handle missing/malformed file.
- **No UI tests** — manual verification appropriate for personal tray app.

## Technology Stack

| Component | Library | Purpose |
|-----------|---------|---------|
| System tray | H.NotifyIcon.Wpf | Tray icon and context menu |
| UI framework | WPF (.NET 8) | Popup window and dark theme |
| HTTP client | System.Net.Http.HttpClient | API calls |
| JSON | System.Text.Json | Deserialize API response and credentials |
| Testing | xUnit + Moq | Unit tests |

## Risks

- The OAuth usage endpoint is undocumented and could change or disappear. Multiple community tools rely on it, which provides some signal that it's stable, but there's no guarantee.
- The exact API response shape needs to be confirmed during implementation. The app is designed to adapt to whatever fields are returned.
- OAuth tokens may expire and require re-authentication via `claude` CLI.
