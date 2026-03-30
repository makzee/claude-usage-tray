# Avalonia Cross-Platform Migration Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the WPF UI with Avalonia UI so the app runs on macOS, Windows, and Linux from a single codebase.

**Architecture:** The Core library stays unchanged. ViewModels move from the WPF project into Core (they have no WPF dependencies except a `CommandManager` reference in `RelayCommand` that must be replaced). The WPF app project is gutted and rebuilt as an Avalonia desktop app with the same visual design.

**Tech Stack:** .NET 8, Avalonia UI 11.x, xUnit + Moq (tests unchanged)

**Spec:** `docs/superpowers/specs/2026-03-30-avalonia-cross-platform-design.md`

---

## File Map

### Core library — files to add (moved from WPF project)

| File | Responsibility |
|---|---|
| `src/ClaudeUsageTray.Core/ViewModels/ViewModelBase.cs` | `INotifyPropertyChanged` base class (unchanged from WPF) |
| `src/ClaudeUsageTray.Core/ViewModels/RelayCommand.cs` | `ICommand` impl (remove WPF `CommandManager`, add `RaiseCanExecuteChanged`) |
| `src/ClaudeUsageTray.Core/ViewModels/UsageViewModel.cs` | Presentation logic (namespace change only) |

### Avalonia app — files to create (replacing WPF)

| File | Responsibility |
|---|---|
| `src/ClaudeUsageTray/ClaudeUsageTray.csproj` | Avalonia project file (replaces WPF csproj) |
| `src/ClaudeUsageTray/Program.cs` | Avalonia `AppBuilder` entry point |
| `src/ClaudeUsageTray/App.axaml` | Application resources, converters, TrayIcon declaration |
| `src/ClaudeUsageTray/App.axaml.cs` | Startup logic: create services, wire up tray + popup |
| `src/ClaudeUsageTray/Views/UsagePopup.axaml` | Popup window XAML (Avalonia syntax) |
| `src/ClaudeUsageTray/Views/UsagePopup.axaml.cs` | Popup code-behind: positioning, escape/deactivate |
| `src/ClaudeUsageTray/Converters/UtilizationColorConverter.cs` | % → `IBrush` (Avalonia API) |
| `src/ClaudeUsageTray/Services/PlatformCredentialService.cs` | OS-aware credential discovery |
| `src/ClaudeUsageTray/Resources/DarkTheme.axaml` | Dark theme (Avalonia styles, no Triggers) |
| `src/ClaudeUsageTray/Assets/icon.png` | Cross-platform icon (converted from icon.ico) |

### Files to delete (WPF-specific)

| File | Why |
|---|---|
| `src/ClaudeUsageTray/App.xaml` | Replaced by `App.axaml` |
| `src/ClaudeUsageTray/App.xaml.cs` | Replaced by `App.axaml.cs` |
| `src/ClaudeUsageTray/AssemblyInfo.cs` | WPF `ThemeInfo` attribute, not needed |
| `src/ClaudeUsageTray/Views/TrayHostWindow.xaml` | Avalonia TrayIcon doesn't need a host window |
| `src/ClaudeUsageTray/Views/TrayHostWindow.xaml.cs` | Same |
| `src/ClaudeUsageTray/Views/UsagePopup.xaml` | Replaced by `.axaml` |
| `src/ClaudeUsageTray/Views/UsagePopup.xaml.cs` | Replaced |
| `src/ClaudeUsageTray/Converters/UtilizationColorConverter.cs` | Replaced (Avalonia API) |
| `src/ClaudeUsageTray/Converters/PercentToWidthConverter.cs` | Not needed — Avalonia uses relative width binding |
| `src/ClaudeUsageTray/Converters/NullToCollapsedConverter.cs` | Not needed — Avalonia uses `IsVisible` bool binding |
| `src/ClaudeUsageTray/Resources/DarkTheme.xaml` | Replaced by `.axaml` |
| `src/ClaudeUsageTray/Services/WindowsCredentialService.cs` | Replaced by `PlatformCredentialService` |
| `src/ClaudeUsageTray/ViewModels/ViewModelBase.cs` | Moved to Core |
| `src/ClaudeUsageTray/ViewModels/RelayCommand.cs` | Moved to Core |
| `src/ClaudeUsageTray/ViewModels/UsageViewModel.cs` | Moved to Core |

### Files to modify

| File | Change |
|---|---|
| `ClaudeUsageTray.slnx` | No change needed (same project paths) |
| `tests/ClaudeUsageTray.Tests/*.cs` | Update `using` namespaces for ViewModels moved to Core |
| `.github/workflows/release.yml` | Multi-platform build matrix |

---

## Task 1: Move ViewModels to Core library

**Files:**
- Create: `src/ClaudeUsageTray.Core/ViewModels/ViewModelBase.cs`
- Create: `src/ClaudeUsageTray.Core/ViewModels/RelayCommand.cs`
- Create: `src/ClaudeUsageTray.Core/ViewModels/UsageViewModel.cs`
- Delete: `src/ClaudeUsageTray/ViewModels/ViewModelBase.cs`
- Delete: `src/ClaudeUsageTray/ViewModels/RelayCommand.cs`
- Delete: `src/ClaudeUsageTray/ViewModels/UsageViewModel.cs`

- [ ] **Step 1: Create `ViewModelBase.cs` in Core**

Create `src/ClaudeUsageTray.Core/ViewModels/ViewModelBase.cs`:

```csharp
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ClaudeUsageTray.Core.ViewModels;

public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
```

- [ ] **Step 2: Create `RelayCommand.cs` in Core**

The WPF version uses `CommandManager.RequerySuggested` which is WPF-specific. Replace with a simple event + `RaiseCanExecuteChanged()` method, and keep async support.

Create `src/ClaudeUsageTray.Core/ViewModels/RelayCommand.cs`:

```csharp
using System.Windows.Input;

namespace ClaudeUsageTray.Core.ViewModels;

public class RelayCommand : ICommand
{
    private readonly Action? _execute;
    private readonly Func<Task>? _executeAsync;
    private readonly Func<bool>? _canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public RelayCommand(Func<Task> executeAsync, Func<bool>? canExecute = null)
    {
        _executeAsync = executeAsync;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

    public async void Execute(object? parameter)
    {
        if (_executeAsync is not null)
        {
            try
            {
                await _executeAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"RelayCommand async error: {ex}");
            }
        }
        else
        {
            _execute?.Invoke();
        }
    }

    public void RaiseCanExecuteChanged()
    {
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
```

- [ ] **Step 3: Create `UsageViewModel.cs` in Core**

Copy the existing file with only a namespace change. `UsageCategoryItem` stays in the same file.

Create `src/ClaudeUsageTray.Core/ViewModels/UsageViewModel.cs`:

```csharp
using System.Collections.ObjectModel;
using System.Net.Http;
using ClaudeUsageTray.Core.Models;
using ClaudeUsageTray.Core.Services;

namespace ClaudeUsageTray.Core.ViewModels;

public class UsageCategoryItem : ViewModelBase
{
    private string _label = "";
    private double _utilization;
    private string _resetText = "";

    public string Label
    {
        get => _label;
        set => SetProperty(ref _label, value);
    }

    public double Utilization
    {
        get => _utilization;
        set => SetProperty(ref _utilization, value);
    }

    public string ResetText
    {
        get => _resetText;
        set => SetProperty(ref _resetText, value);
    }
}

public class UsageViewModel : ViewModelBase
{
    private static readonly Dictionary<string, string> KnownLabels = new()
    {
        ["five_hour"] = "Session",
        ["seven_day"] = "Weekly (All Models)",
        ["seven_day_sonnet"] = "Weekly (Sonnet)",
        ["seven_day_opus"] = "Weekly (Opus)",
        ["seven_day_cowork"] = "Weekly (Cowork)",
        ["seven_day_oauth_apps"] = "Weekly (OAuth Apps)",
    };

    private static readonly List<string> DisplayOrder = new()
    {
        "five_hour", "seven_day", "seven_day_sonnet", "seven_day_opus",
        "seven_day_cowork", "seven_day_oauth_apps"
    };

    private readonly IUsageService _usageService;
    private string _statusText = "";
    private bool _isLoading;
    private string? _errorMessage;
    private DateTimeOffset? _lastUpdated;

    public UsageViewModel(IUsageService usageService)
    {
        _usageService = usageService;
        RefreshCommand = new RelayCommand(() => RefreshAsync());
    }

    public ObservableCollection<UsageCategoryItem> Categories { get; } = new();

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public RelayCommand RefreshCommand { get; }

    public async Task RefreshAsync()
    {
        IsLoading = true;
        StatusText = "Updating...";
        ErrorMessage = null;

        try
        {
            var response = await _usageService.GetUsageAsync();
            _lastUpdated = DateTimeOffset.Now;

            Categories.Clear();

            var added = new HashSet<string>();

            foreach (var key in DisplayOrder)
            {
                if (response.Categories.TryGetValue(key, out var cat))
                {
                    Categories.Add(CreateItem(key, cat));
                    added.Add(key);
                }
            }

            foreach (var kvp in response.Categories.OrderBy(k => k.Key))
            {
                if (!added.Contains(kvp.Key))
                {
                    Categories.Add(CreateItem(kvp.Key, kvp.Value));
                }
            }

            UpdateStatusText();
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            ErrorMessage = "Not signed in to Claude Code. Run 'claude' to authenticate.";
            StatusText = "Authentication failed";
        }
        catch (Exception)
        {
            if (_lastUpdated.HasValue)
            {
                ErrorMessage = "Update failed — showing stale data";
                UpdateStatusText();
            }
            else
            {
                ErrorMessage = "Unable to reach Anthropic.";
                StatusText = "Update failed";
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    public void UpdateStatusText()
    {
        if (_lastUpdated is null)
        {
            StatusText = "";
            return;
        }

        var elapsed = DateTimeOffset.Now - _lastUpdated.Value;

        StatusText = elapsed.TotalSeconds < 10
            ? "Updated just now"
            : elapsed.TotalMinutes < 1
                ? $"Updated {(int)elapsed.TotalSeconds}s ago"
                : elapsed.TotalHours < 1
                    ? $"Updated {(int)elapsed.TotalMinutes}m ago"
                    : $"Updated {(int)elapsed.TotalHours}h {elapsed.Minutes}m ago";
    }

    private static UsageCategoryItem CreateItem(string key, UsageCategory cat)
    {
        return new UsageCategoryItem
        {
            Label = FormatLabel(key),
            Utilization = cat.Utilization,
            ResetText = FormatResetTime(key, cat.ResetsAt)
        };
    }

    private static string FormatLabel(string key)
    {
        if (KnownLabels.TryGetValue(key, out var label))
            return label;

        return string.Join(" ", key.Split('_')
            .Where(w => w.Length > 0)
            .Select(w => char.ToUpper(w[0]) + w[1..]));
    }

    private static string FormatResetTime(string key, DateTimeOffset resetsAt)
    {
        var remaining = resetsAt - DateTimeOffset.Now;

        if (remaining.TotalSeconds <= 0)
            return "Resetting soon";

        if (key == "five_hour" || remaining.TotalHours < 12)
        {
            if (remaining.TotalMinutes < 1)
                return "Resets in < 1 minute";
            if (remaining.TotalHours < 1)
                return $"Resets in {(int)Math.Round(remaining.TotalMinutes)}m";
            return $"Resets in {(int)remaining.TotalHours}h {remaining.Minutes}m";
        }

        var rounded = new DateTimeOffset(
            resetsAt.Year, resetsAt.Month, resetsAt.Day,
            resetsAt.Hour, resetsAt.Minute, 0, resetsAt.Offset);
        if (resetsAt.Second >= 30)
            rounded = rounded.AddMinutes(1);
        var local = rounded.ToLocalTime();
        return $"Resets {local:ddd h:mm tt}";
    }
}
```

- [ ] **Step 4: Delete old ViewModel files from WPF project**

```bash
rm src/ClaudeUsageTray/ViewModels/ViewModelBase.cs
rm src/ClaudeUsageTray/ViewModels/RelayCommand.cs
rm src/ClaudeUsageTray/ViewModels/UsageViewModel.cs
```

- [ ] **Step 5: Verify Core library builds**

```bash
dotnet build src/ClaudeUsageTray.Core/
```

Expected: Build succeeded.

- [ ] **Step 6: Update test namespaces**

In all test files under `tests/ClaudeUsageTray.Tests/`, no ViewModel imports exist (tests only test Core services). Verify:

```bash
grep -r "ClaudeUsageTray.ViewModels" tests/
```

Expected: No output (tests don't reference ViewModels). If any matches, update them to `ClaudeUsageTray.Core.ViewModels`.

- [ ] **Step 7: Verify tests pass**

```bash
dotnet test tests/ClaudeUsageTray.Tests/
```

Expected: All tests pass.

- [ ] **Step 8: Commit**

```bash
git add src/ClaudeUsageTray.Core/ViewModels/
git add src/ClaudeUsageTray/ViewModels/  # stages deletions
git commit -m "refactor: move ViewModels to Core library for cross-platform reuse"
```

---

## Task 2: Replace WPF csproj with Avalonia csproj

**Files:**
- Modify: `src/ClaudeUsageTray/ClaudeUsageTray.csproj`

- [ ] **Step 1: Replace the csproj contents**

Replace `src/ClaudeUsageTray/ClaudeUsageTray.csproj` with:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Avalonia" Version="11.2.7" />
    <PackageReference Include="Avalonia.Desktop" Version="11.2.7" />
    <PackageReference Include="Avalonia.Themes.Fluent" Version="11.2.7" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\ClaudeUsageTray.Core\ClaudeUsageTray.Core.csproj" />
  </ItemGroup>

</Project>
```

- [ ] **Step 2: Delete WPF-specific files that will be replaced**

```bash
rm src/ClaudeUsageTray/AssemblyInfo.cs
rm src/ClaudeUsageTray/App.xaml
rm src/ClaudeUsageTray/App.xaml.cs
rm src/ClaudeUsageTray/Views/TrayHostWindow.xaml
rm src/ClaudeUsageTray/Views/TrayHostWindow.xaml.cs
rm src/ClaudeUsageTray/Views/UsagePopup.xaml
rm src/ClaudeUsageTray/Views/UsagePopup.xaml.cs
rm src/ClaudeUsageTray/Converters/UtilizationColorConverter.cs
rm src/ClaudeUsageTray/Converters/PercentToWidthConverter.cs
rm src/ClaudeUsageTray/Converters/NullToCollapsedConverter.cs
rm src/ClaudeUsageTray/Resources/DarkTheme.xaml
rm src/ClaudeUsageTray/Services/WindowsCredentialService.cs
```

- [ ] **Step 3: Commit**

```bash
git add -A src/ClaudeUsageTray/
git commit -m "chore: replace WPF project with Avalonia csproj, delete WPF files"
```

---

## Task 3: Create Avalonia app entry point and DarkTheme

**Files:**
- Create: `src/ClaudeUsageTray/Program.cs`
- Create: `src/ClaudeUsageTray/App.axaml`
- Create: `src/ClaudeUsageTray/App.axaml.cs`
- Create: `src/ClaudeUsageTray/Resources/DarkTheme.axaml`

- [ ] **Step 1: Create `Program.cs`**

Create `src/ClaudeUsageTray/Program.cs`:

```csharp
using Avalonia;

namespace ClaudeUsageTray;

class Program
{
    public static void Main(string[] args)
        => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>().UsePlatformDetect();
}
```

- [ ] **Step 2: Create `DarkTheme.axaml`**

Create `src/ClaudeUsageTray/Resources/DarkTheme.axaml`:

```xml
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

    <Color x:Key="BackgroundColor">#FF1A1A2E</Color>
    <Color x:Key="SurfaceColor">#FF22223A</Color>
    <Color x:Key="BorderColor">#FF2A2A4A</Color>
    <Color x:Key="TextColor">#FFE0E0E0</Color>
    <Color x:Key="TextSecondaryColor">#FFBBBBBB</Color>
    <Color x:Key="AccentColor">#FF90CAF9</Color>
    <Color x:Key="PositiveColor">#FF4CAF50</Color>
    <Color x:Key="WarningColor">#FFFFC107</Color>
    <Color x:Key="NegativeColor">#FFF44336</Color>
    <Color x:Key="ProgressTrackColor">#FF333355</Color>

    <SolidColorBrush x:Key="BackgroundBrush" Color="{StaticResource BackgroundColor}"/>
    <SolidColorBrush x:Key="SurfaceBrush" Color="{StaticResource SurfaceColor}"/>
    <SolidColorBrush x:Key="BorderBrush" Color="{StaticResource BorderColor}"/>
    <SolidColorBrush x:Key="TextBrush" Color="{StaticResource TextColor}"/>
    <SolidColorBrush x:Key="TextSecondaryBrush" Color="{StaticResource TextSecondaryColor}"/>
    <SolidColorBrush x:Key="AccentBrush" Color="{StaticResource AccentColor}"/>
    <SolidColorBrush x:Key="PositiveBrush" Color="{StaticResource PositiveColor}"/>
    <SolidColorBrush x:Key="WarningBrush" Color="{StaticResource WarningColor}"/>
    <SolidColorBrush x:Key="NegativeBrush" Color="{StaticResource NegativeColor}"/>
    <SolidColorBrush x:Key="ProgressTrackBrush" Color="{StaticResource ProgressTrackColor}"/>

    <!-- Button style: Avalonia uses Styles with pseudoclasses instead of Triggers -->
    <ControlTheme x:Key="DarkButton" TargetType="Button">
        <Setter Property="Background" Value="{StaticResource SurfaceBrush}"/>
        <Setter Property="Foreground" Value="{StaticResource TextBrush}"/>
        <Setter Property="BorderBrush" Value="{StaticResource BorderBrush}"/>
        <Setter Property="BorderThickness" Value="1"/>
        <Setter Property="CornerRadius" Value="4"/>
        <Setter Property="Padding" Value="12,4"/>
        <Setter Property="Cursor" Value="Hand"/>
        <Style Selector="^:pointerover /template/ ContentPresenter#PART_ContentPresenter">
            <Setter Property="Background" Value="#FF3A3A5A"/>
        </Style>
    </ControlTheme>

</ResourceDictionary>
```

- [ ] **Step 3: Create `App.axaml`**

Create `src/ClaudeUsageTray/App.axaml`:

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:converters="clr-namespace:ClaudeUsageTray.Converters"
             x:Class="ClaudeUsageTray.App">

    <Application.Styles>
        <FluentTheme />
    </Application.Styles>

    <Application.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <ResourceInclude Source="/Resources/DarkTheme.axaml"/>
            </ResourceDictionary.MergedDictionaries>

            <converters:UtilizationColorConverter x:Key="UtilizationColor"/>
        </ResourceDictionary>
    </Application.Resources>

</Application>
```

- [ ] **Step 4: Create `App.axaml.cs`**

Create `src/ClaudeUsageTray/App.axaml.cs`:

```csharp
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using ClaudeUsageTray.Core.Services;
using ClaudeUsageTray.Core.ViewModels;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.Views;

namespace ClaudeUsageTray;

public partial class App : Application
{
    private HttpClient? _httpClient;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            var credentialService = new PlatformCredentialService();
            _httpClient = new HttpClient();
            var usageService = new UsageService(_httpClient, credentialService);
            var viewModel = new UsageViewModel(usageService);

            var popup = new UsagePopup { DataContext = viewModel };

            var trayIcon = new TrayIcon
            {
                Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://ClaudeUsageTray/Assets/icon.png"))),
                ToolTipText = "Claude Usage",
                Menu = new NativeMenu()
            };

            var showItem = new NativeMenuItem("Show Usage");
            showItem.Click += async (_, _) =>
            {
                viewModel.UpdateStatusText();
                popup.ShowAtTray();
                await viewModel.RefreshAsync();
            };

            var quitItem = new NativeMenuItem("Quit");
            quitItem.Click += (_, _) =>
            {
                trayIcon.Dispose();
                desktop.Shutdown();
            };

            trayIcon.Menu.Items.Add(showItem);
            trayIcon.Menu.Items.Add(new NativeMenuItemSeparator());
            trayIcon.Menu.Items.Add(quitItem);

            trayIcon.Clicked += async (_, _) =>
            {
                if (popup.IsVisible)
                {
                    popup.Hide();
                }
                else
                {
                    viewModel.UpdateStatusText();
                    popup.ShowAtTray();
                    await viewModel.RefreshAsync();
                }
            };

            trayIcon.IsVisible = true;
        }

        base.OnFrameworkInitializationCompleted();
    }
}
```

- [ ] **Step 5: Verify it compiles (will fail — missing files created in next tasks)**

This step is a checkpoint. The project won't compile yet because `UsagePopup`, `UtilizationColorConverter`, and `PlatformCredentialService` don't exist. That's expected.

- [ ] **Step 6: Commit**

```bash
git add src/ClaudeUsageTray/Program.cs src/ClaudeUsageTray/App.axaml src/ClaudeUsageTray/App.axaml.cs src/ClaudeUsageTray/Resources/DarkTheme.axaml
git commit -m "feat: add Avalonia app entry point and dark theme"
```

---

## Task 4: Create UtilizationColorConverter for Avalonia

**Files:**
- Create: `src/ClaudeUsageTray/Converters/UtilizationColorConverter.cs`

- [ ] **Step 1: Create the converter**

Create `src/ClaudeUsageTray/Converters/UtilizationColorConverter.cs`:

```csharp
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace ClaudeUsageTray.Converters;

public class UtilizationColorConverter : IValueConverter
{
    private static readonly ISolidColorBrush Green = new SolidColorBrush(Color.Parse("#4CAF50"));
    private static readonly ISolidColorBrush Yellow = new SolidColorBrush(Color.Parse("#FFC107"));
    private static readonly ISolidColorBrush Red = new SolidColorBrush(Color.Parse("#F44336"));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double utilization)
        {
            return utilization switch
            {
                < 60 => Green,
                < 85 => Yellow,
                _ => Red
            };
        }
        return Green;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
```

- [ ] **Step 2: Commit**

```bash
git add src/ClaudeUsageTray/Converters/UtilizationColorConverter.cs
git commit -m "feat: add UtilizationColorConverter for Avalonia"
```

---

## Task 5: Create PlatformCredentialService

**Files:**
- Create: `src/ClaudeUsageTray/Services/PlatformCredentialService.cs`

- [ ] **Step 1: Create the service**

Create `src/ClaudeUsageTray/Services/PlatformCredentialService.cs`:

```csharp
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
```

- [ ] **Step 2: Commit**

```bash
git add src/ClaudeUsageTray/Services/PlatformCredentialService.cs
git commit -m "feat: add PlatformCredentialService with OS-aware credential discovery"
```

---

## Task 6: Create UsagePopup view and icon

**Files:**
- Create: `src/ClaudeUsageTray/Views/UsagePopup.axaml`
- Create: `src/ClaudeUsageTray/Views/UsagePopup.axaml.cs`
- Create: `src/ClaudeUsageTray/Assets/icon.png`

- [ ] **Step 1: Convert icon to PNG**

The existing `Assets/icon.ico` needs a PNG version. Use ImageMagick or a manual conversion:

```bash
# If ImageMagick is available:
convert src/ClaudeUsageTray/Assets/icon.ico src/ClaudeUsageTray/Assets/icon.png
# Otherwise, manually create a 64x64 or 128x128 PNG version of the icon
```

If conversion tools aren't available, copy the .ico and rename — Avalonia can load .ico files too. In that case, update the `AssetLoader.Open` URI in `App.axaml.cs` to use `icon.ico` instead of `icon.png`.

- [ ] **Step 2: Create `UsagePopup.axaml`**

Avalonia differences from WPF:
- `DockPanel.Dock` → Avalonia uses `DockPanel.Dock` (same)
- `Visibility.Collapsed` → `IsVisible="False"` (bool binding)
- No `MultiBinding` for progress bar width → use a `Grid` with `ColumnDefinitions` using `*` proportional sizing
- `DropShadowEffect` → `BoxShadow` on Border
- `StringFormat` → Avalonia uses `StringFormat` in Binding (same syntax)
- `RelativeSource AncestorType` → not needed with Grid approach

Create `src/ClaudeUsageTray/Views/UsagePopup.axaml`:

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        x:Class="ClaudeUsageTray.Views.UsagePopup"
        SystemDecorations="None"
        TransparencyLevelHint="Transparent"
        Background="Transparent"
        ShowInTaskbar="False"
        Topmost="True"
        SizeToContent="WidthAndHeight"
        MinWidth="300"
        CanResize="False">

    <Border Background="{StaticResource BackgroundBrush}"
            BorderBrush="{StaticResource BorderBrush}"
            BorderThickness="1"
            CornerRadius="8"
            Padding="16"
            Margin="4"
            BoxShadow="0 2 12 0 #66000000">

        <StackPanel>
            <!-- Title -->
            <TextBlock Text="Claude Usage"
                       Foreground="{StaticResource TextBrush}"
                       FontSize="17" FontWeight="SemiBold"
                       Margin="0,0,0,12"/>

            <!-- Error message -->
            <TextBlock Text="{Binding ErrorMessage}"
                       Foreground="{StaticResource NegativeBrush}"
                       FontSize="14"
                       TextWrapping="Wrap"
                       MaxWidth="280"
                       Margin="0,0,0,8"
                       IsVisible="{Binding ErrorMessage, Converter={x:Static StringConverters.IsNotNullOrEmpty}}"/>

            <!-- Usage categories -->
            <ItemsControl ItemsSource="{Binding Categories}">
                <ItemsControl.ItemTemplate>
                    <DataTemplate>
                        <StackPanel Margin="0,0,0,12">
                            <!-- Label and percentage -->
                            <DockPanel Margin="0,0,0,4">
                                <TextBlock Text="{Binding Label}"
                                           Foreground="{StaticResource TextBrush}"
                                           FontSize="15"
                                           DockPanel.Dock="Left"/>
                                <TextBlock Foreground="{Binding Utilization, Converter={StaticResource UtilizationColor}}"
                                           FontSize="15" FontWeight="SemiBold"
                                           HorizontalAlignment="Right"
                                           Text="{Binding Utilization, StringFormat={}{0:F0}%}"/>
                            </DockPanel>

                            <!-- Progress bar using Grid with proportional columns -->
                            <Panel Height="6">
                                <Border Background="{StaticResource ProgressTrackBrush}"
                                        CornerRadius="3"/>
                                <Border CornerRadius="3"
                                        HorizontalAlignment="Left"
                                        Background="{Binding Utilization, Converter={StaticResource UtilizationColor}}"
                                        Width="{Binding Utilization, Converter={StaticResource PercentToWidth}}"/>
                            </Panel>

                            <!-- Reset time -->
                            <TextBlock Text="{Binding ResetText}"
                                       Foreground="{StaticResource TextSecondaryBrush}"
                                       FontSize="13"
                                       Margin="0,3,0,0"/>
                        </StackPanel>
                    </DataTemplate>
                </ItemsControl.ItemTemplate>
            </ItemsControl>

            <!-- Footer: status + refresh -->
            <DockPanel Margin="0,4,0,0">
                <TextBlock Text="{Binding StatusText}"
                           Foreground="{StaticResource TextSecondaryBrush}"
                           FontSize="13"
                           VerticalAlignment="Center"
                           DockPanel.Dock="Left"/>
                <Button Content="Refresh"
                        Command="{Binding RefreshCommand}"
                        FontSize="13"
                        Padding="8,3"
                        HorizontalAlignment="Right"
                        Theme="{StaticResource DarkButton}"/>
            </DockPanel>
        </StackPanel>
    </Border>
</Window>
```

Note: The progress bar uses a simple `Width` binding via a converter that returns a fixed pixel width. We need a simple converter for this. Add to `App.axaml` resources and create the converter (see next step).

- [ ] **Step 3: Add PercentToWidth converter**

Actually, a simpler approach: use a `Border` with `Width` binding where the converter maps percentage to a pixel width based on a fixed max (e.g., 268px = 300 MinWidth - 32 padding). But a cleaner approach in Avalonia is to use a `ProgressBar` control styled to match. However, to keep it closest to the current design, we'll add a simple converter.

Update `src/ClaudeUsageTray/Converters/UtilizationColorConverter.cs` to add the converter in the same file:

Add this class to a new file `src/ClaudeUsageTray/Converters/PercentToWidthConverter.cs`:

```csharp
using System.Globalization;
using Avalonia.Data.Converters;

namespace ClaudeUsageTray.Converters;

public class PercentToWidthConverter : IValueConverter
{
    // Max width of the progress bar track (matches popup MinWidth - padding)
    private const double MaxWidth = 268;

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double percent)
            return Math.Max(0, Math.Min(MaxWidth, MaxWidth * percent / 100.0));
        return 0.0;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
```

Then update `App.axaml` to register it — add inside the `<ResourceDictionary>`:

```xml
<converters:PercentToWidthConverter x:Key="PercentToWidth"/>
```

So the full resources section in `App.axaml` becomes:

```xml
    <Application.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <ResourceInclude Source="/Resources/DarkTheme.axaml"/>
            </ResourceDictionary.MergedDictionaries>

            <converters:UtilizationColorConverter x:Key="UtilizationColor"/>
            <converters:PercentToWidthConverter x:Key="PercentToWidth"/>
        </ResourceDictionary>
    </Application.Resources>
```

- [ ] **Step 4: Create `UsagePopup.axaml.cs`**

Create `src/ClaudeUsageTray/Views/UsagePopup.axaml.cs`:

```csharp
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace ClaudeUsageTray.Views;

public partial class UsagePopup : Window
{
    public UsagePopup()
    {
        InitializeComponent();

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
                Hide();
        };

        Deactivated += (_, _) => Hide();
    }

    public void ShowAtTray()
    {
        Show();
        PositionAtTray();
        Activate();
    }

    private void PositionAtTray()
    {
        var screen = Screens.Primary;
        if (screen is null) return;

        var workArea = screen.WorkingArea;
        var scaling = screen.Scaling;

        // Convert working area from physical pixels to logical pixels
        var areaWidth = workArea.Width / scaling;
        var areaHeight = workArea.Height / scaling;
        var areaX = workArea.X / scaling;
        var areaY = workArea.Y / scaling;

        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            // macOS: top-right (menu bar is at top)
            Position = new PixelPoint(
                (int)((areaX + areaWidth - Width - 8) * scaling),
                (int)((areaY + 8) * scaling));
        }
        else
        {
            // Windows/Linux: bottom-right (taskbar is at bottom)
            Position = new PixelPoint(
                (int)((areaX + areaWidth - Width - 8) * scaling),
                (int)((areaY + areaHeight - Height - 8) * scaling));
        }
    }
}
```

- [ ] **Step 5: Verify the project builds**

```bash
dotnet build src/ClaudeUsageTray/
```

Expected: Build succeeded. If the icon file is missing, the build will still succeed — the icon is loaded at runtime.

- [ ] **Step 6: Commit**

```bash
git add src/ClaudeUsageTray/Views/ src/ClaudeUsageTray/Converters/PercentToWidthConverter.cs src/ClaudeUsageTray/App.axaml
git commit -m "feat: add UsagePopup view and converters for Avalonia"
```

---

## Task 7: Create icon asset and verify full build

**Files:**
- Create: `src/ClaudeUsageTray/Assets/icon.png`
- Delete: `src/ClaudeUsageTray/Assets/icon.ico` (optional — keep if you want)

- [ ] **Step 1: Convert or create icon**

```bash
# Option A: If ImageMagick is available
convert src/ClaudeUsageTray/Assets/icon.ico[0] -resize 128x128 src/ClaudeUsageTray/Assets/icon.png

# Option B: If not available, Avalonia can load .ico files too.
# Just update App.axaml.cs to reference icon.ico:
# new WindowIcon(AssetLoader.Open(new Uri("avares://ClaudeUsageTray/Assets/icon.ico")))
```

Ensure the asset is included in the project. Add to `ClaudeUsageTray.csproj` if not auto-included:

```xml
<ItemGroup>
    <AvaloniaResource Include="Assets\icon.png" />
</ItemGroup>
```

- [ ] **Step 2: Full build and test**

```bash
dotnet build
dotnet test
```

Expected: Build succeeded. All tests pass.

- [ ] **Step 3: Commit**

```bash
git add src/ClaudeUsageTray/Assets/ src/ClaudeUsageTray/ClaudeUsageTray.csproj
git commit -m "feat: add cross-platform icon asset"
```

---

## Task 8: Add macOS Info.plist for menu-bar-only app

**Files:**
- Create: `src/ClaudeUsageTray/Info.plist`

- [ ] **Step 1: Create `Info.plist`**

This tells macOS to run as a menu bar agent (no Dock icon, no main window).

Create `src/ClaudeUsageTray/Info.plist`:

```xml
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key>
    <string>Claude Usage Tray</string>
    <key>CFBundleIdentifier</key>
    <string>com.eikeconsulting.claude-usage-tray</string>
    <key>CFBundleVersion</key>
    <string>1.0.0</string>
    <key>CFBundleShortVersionString</key>
    <string>1.0.0</string>
    <key>LSUIElement</key>
    <true/>
</dict>
</plist>
```

`LSUIElement=true` hides the app from the Dock so it behaves as a pure menu bar app.

- [ ] **Step 2: Include Info.plist in the project**

Add to `src/ClaudeUsageTray/ClaudeUsageTray.csproj` inside the existing `<Project>`:

```xml
  <ItemGroup Condition="$([MSBuild]::IsOSPlatform('osx'))">
    <Content Include="Info.plist">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </Content>
  </ItemGroup>
```

- [ ] **Step 3: Commit**

```bash
git add src/ClaudeUsageTray/Info.plist src/ClaudeUsageTray/ClaudeUsageTray.csproj
git commit -m "feat: add macOS Info.plist for menu-bar-only app"
```

---

## Task 9: Update GitHub Actions release workflow

**Files:**
- Modify: `.github/workflows/release.yml`

- [ ] **Step 1: Replace the workflow with a multi-platform matrix build**

Replace `.github/workflows/release.yml` with:

```yaml
name: Release

on:
  push:
    tags:
      - 'v*'

permissions:
  contents: write

jobs:
  build:
    strategy:
      matrix:
        include:
          - os: windows-latest
            rid: win-x64
            artifact: ClaudeUsageTray-win-x64
          - os: macos-latest
            rid: osx-arm64
            artifact: ClaudeUsageTray-osx-arm64
          - os: macos-13
            rid: osx-x64
            artifact: ClaudeUsageTray-osx-x64
          - os: ubuntu-latest
            rid: linux-x64
            artifact: ClaudeUsageTray-linux-x64

    runs-on: ${{ matrix.os }}
    steps:
      - uses: actions/checkout@v4

      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.0.x'

      - name: Restore
        run: dotnet restore

      - name: Build
        run: dotnet build --configuration Release --no-restore

      - name: Test
        run: dotnet test --configuration Release --no-build

      - name: Publish
        run: dotnet publish src/ClaudeUsageTray/ -r ${{ matrix.rid }} -c Release -o ./publish

      - name: Upload artifact
        uses: actions/upload-artifact@v4
        with:
          name: ${{ matrix.artifact }}
          path: ./publish/

  release:
    needs: build
    runs-on: ubuntu-latest
    steps:
      - name: Download all artifacts
        uses: actions/download-artifact@v4
        with:
          path: artifacts

      - name: Zip artifacts
        run: |
          cd artifacts
          for dir in */; do
            name="${dir%/}"
            zip -r "../${name}-${{ github.ref_name }}.zip" "$dir"
          done

      - name: Create GitHub Release
        uses: softprops/action-gh-release@v2
        with:
          files: "*.zip"
          generate_release_notes: true
```

- [ ] **Step 2: Commit**

```bash
git add .github/workflows/release.yml
git commit -m "ci: update release workflow for multi-platform builds"
```

---

## Task 10: Update README

**Files:**
- Modify: `README.md`

- [ ] **Step 1: Update README to reflect cross-platform support**

Key changes:
- Title/description: remove "Windows system tray" → "cross-platform system tray / menu bar"
- Badges: add macOS and Linux
- Requirements: .NET 8 Runtime (not Desktop Runtime), add macOS/Linux sections
- Building: update publish commands
- Remove Windows SmartScreen note, add macOS Gatekeeper note

Update the header, badges, requirements, and build sections. Keep the rest (How It Works, Authentication, Contributing) largely the same but update platform references.

- [ ] **Step 2: Commit**

```bash
git add README.md
git commit -m "docs: update README for cross-platform support"
```

---

## Task 11: Smoke test on current platform

- [ ] **Step 1: Run the full build**

```bash
dotnet build
```

Expected: Build succeeded.

- [ ] **Step 2: Run all tests**

```bash
dotnet test
```

Expected: All tests pass (they test Core, which is unchanged).

- [ ] **Step 3: Run the app**

```bash
dotnet run --project src/ClaudeUsageTray/
```

Expected: A tray icon appears. Clicking it shows the usage popup with the dark theme. On Windows it appears in the system tray (bottom-right). On macOS it would appear in the menu bar. On Linux it appears in the notification area.

- [ ] **Step 4: Verify popup behavior**

- Click tray icon → popup appears with usage data
- Press Escape → popup closes
- Click away from popup → popup closes
- Right-click tray → context menu with "Show Usage" and "Quit"
- Click "Quit" → app exits

- [ ] **Step 5: Final commit if any fixes were needed**

```bash
git add -A
git commit -m "fix: address smoke test findings"
```

Only create this commit if fixes were needed. Skip if everything passed.
