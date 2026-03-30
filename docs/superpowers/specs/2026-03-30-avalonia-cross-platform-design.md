# Avalonia Cross-Platform Migration

**Date:** 2026-03-30
**Status:** Approved
**Branch:** `zq/feat/avalonia-cross-platform`

## Goal

Replace the Windows-only WPF UI with Avalonia UI to support macOS, Windows, and Linux from a single codebase.

## Architecture

### Project structure

```
src/
  ClaudeUsageTray.Core/              # Unchanged — models, services
    Models/
      UsageData.cs
    Services/
      IUsageService.cs
      UsageService.cs
      CredentialService.cs
    ViewModels/                      # Moved from WPF project (already platform-agnostic)
      ViewModelBase.cs
      RelayCommand.cs
      UsageViewModel.cs

  ClaudeUsageTray/                   # Replaced: Avalonia app (was WPF)
    App.axaml / App.axaml.cs         # Entry point + TrayIcon declaration
    Program.cs                       # Avalonia AppBuilder entry point
    Views/
      UsagePopup.axaml(.cs)          # Popup window
    Converters/
      UtilizationColorConverter.cs   # Adapted for Avalonia IBrush
      PercentToWidthConverter.cs     # Adapted for Avalonia IMultiValueConverter
    Services/
      PlatformCredentialService.cs   # Replaces WindowsCredentialService
    Resources/
      DarkTheme.axaml                # Avalonia resource dictionary
    Assets/
      app-icon.png                   # Cross-platform icon (converted from existing icon.ico)

tests/
  ClaudeUsageTray.Tests/             # Unchanged
```

### What stays in Core (unchanged)

- `UsageCategory`, `UsageResponse` — data models
- `IUsageService`, `UsageService` — API client
- `CredentialService` — base class for file-based token reading

### What moves to Core (already platform-agnostic)

- `ViewModelBase` — `INotifyPropertyChanged` base
- `RelayCommand` — `ICommand` implementation. Note: uses `System.Windows.Input.ICommand` which is a historical namespace that lives in the cross-platform `System.Runtime` assembly in .NET 8 — compiles fine under plain `net8.0`, no changes needed.
- `UsageViewModel` — presentation logic, label formatting, reset time formatting

### What gets replaced (WPF -> Avalonia)

| WPF (deleted) | Avalonia (new) |
|---|---|
| `App.xaml/.cs` | `App.axaml/.cs` + `Program.cs` |
| `TrayHostWindow.xaml/.cs` | `TrayIcon` in `App.axaml` (no host window needed) |
| `UsagePopup.xaml/.cs` | `Views/UsagePopup.axaml/.cs` |
| `DarkTheme.xaml` | `Resources/DarkTheme.axaml` |
| `WindowsCredentialService.cs` | `PlatformCredentialService.cs` |
| `UtilizationColorConverter.cs` | Adapted for `Avalonia.Media.IBrush` |
| `PercentToWidthConverter.cs` | Adapted for Avalonia `IMultiValueConverter` |
| `NullToCollapsedConverter.cs` | Replaced with `IsVisible` bool binding |

## UI & Popup Behavior

### TrayIcon

Declared in `App.axaml` using Avalonia's built-in `TrayIcon` + `NativeMenu`:

```xml
<TrayIcon.Icons>
  <TrayIcons>
    <TrayIcon Icon="/Assets/app-icon.png"
              ToolTipText="Claude Usage"
              Command="{Binding TogglePopupCommand}">
      <TrayIcon.Menu>
        <NativeMenu>
          <NativeMenuItem Header="Show Usage" Command="{Binding ShowUsageCommand}" />
          <NativeMenuItemSeparator />
          <NativeMenuItem Header="Quit" Command="{Binding QuitCommand}" />
        </NativeMenu>
      </TrayIcon.Menu>
    </TrayIcon>
  </TrayIcons>
</TrayIcon.Icons>
```

- Left-click toggles the usage popup
- Right-click shows context menu
- macOS: appears in menu bar (top-right). Windows: system tray (bottom-right). Avalonia handles this automatically.

### Popup window

Same design as current WPF popup:

- Frameless, transparent, topmost, auto-sized
- Dark theme (#1A1A2E background, 8px corner radius, drop shadow)
- Color-coded progress bars: green 0-60%, yellow 60-85%, red 85%+
- Closes on Escape key or window deactivation

### Popup positioning

Platform-aware anchor point:

- **Windows:** bottom-right of screen (above taskbar)
- **macOS:** top-right of screen (below menu bar)
- Runtime OS detection to choose anchor

## Platform Credential Service

Single `PlatformCredentialService` extending `CredentialService`:

```
if Windows:
    1. Check %USERPROFILE%\.claude\.credentials.json
    2. Fallback: scan \\wsl.localhost\{distro}\home\{user}\.claude
if macOS or Linux:
    1. Check ~/.claude/.credentials.json
```

No Keychain integration for v1. Claude Code writes `~/.claude/.credentials.json` on all platforms, so file-based reading is sufficient.

## Dependencies

### Removed

- `H.NotifyIcon.Wpf` — WPF-specific tray icon package

### Added

- `Avalonia` — core UI framework
- `Avalonia.Desktop` — desktop platform support
- `Avalonia.Themes.Fluent` — built-in theme (customized with DarkTheme.axaml overrides)

### Target framework

- WPF project (current): `net8.0-windows10.0.19041`
- Avalonia project (new): `net8.0` (cross-platform, no OS suffix)
- Core library: `net8.0` (unchanged)

## Build & Publish

```bash
# Dev build (current platform)
dotnet build
dotnet test

# Platform-specific publish
dotnet publish src/ClaudeUsageTray/ -r osx-arm64 -c Release    # macOS Apple Silicon
dotnet publish src/ClaudeUsageTray/ -r osx-x64 -c Release      # macOS Intel
dotnet publish src/ClaudeUsageTray/ -r win-x64 -c Release      # Windows
dotnet publish src/ClaudeUsageTray/ -r linux-x64 -c Release    # Linux
```

### macOS app bundle

Add `Info.plist` with `LSUIElement=true` to hide from Dock (menu-bar-only app). Avalonia supports `.app` bundle generation.

### Release workflow

Update existing GitHub Actions workflow to build for multiple RIDs (win-x64, osx-arm64, osx-x64, linux-x64) instead of Windows-only.

## Risks

| Risk | Severity | Mitigation |
|---|---|---|
| Popup positioning near tray icon varies by OS | Low | Runtime OS detection for anchor point |
| Dark theme renders slightly differently than WPF | Low | Visual testing on each platform |
| `UtilizationColorConverter` API difference | Low | Minor adaptation: `IBrush` instead of WPF `SolidColorBrush` |
| Core library and tests untouched | None | Business logic guaranteed correct through migration |

## Icon Migration

The current project uses `Assets/icon.ico` (Windows ICO format). Avalonia supports `.ico` on Windows but `.png` is preferred for cross-platform. Convert the existing icon to `.png` and include both formats — `.png` as the primary asset, `.ico` retained for Windows executable embedding if needed.

## Out of Scope

- macOS Keychain integration (file-based credentials work fine)
- Auto-start on login (separate feature)
- Notifications when approaching limits (separate feature)
- Mobile support (iOS/Android)
