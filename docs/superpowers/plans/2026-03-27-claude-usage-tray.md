# Claude Usage Tray Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a Windows system tray app that shows Claude Code usage limits (session and weekly) on demand via a borderless popup.

**Architecture:** Single .NET 8 WPF process. H.NotifyIcon.Wpf manages the tray icon. Left-click fetches usage data from the Anthropic OAuth endpoint and displays it in a borderless dark-themed popup positioned above the taskbar. No background polling.

**Tech Stack:** .NET 8, WPF, H.NotifyIcon.Wpf, System.Net.Http, System.Text.Json, xUnit, Moq

**Spec:** `docs/superpowers/specs/2026-03-27-claude-usage-tray-design.md`

**Reference project:** `/home/reike/projects/StockTracker/` — follow its patterns for MVVM, dark theme, tray icon, and test structure.

**API response shape** (confirmed by testing the endpoint):
```json
{
    "five_hour": { "utilization": 8.0, "resets_at": "2026-03-28T03:00:00.060433+00:00" },
    "seven_day": { "utilization": 1.0, "resets_at": "2026-04-03T22:00:00.060451+00:00" },
    "seven_day_oauth_apps": null,
    "seven_day_opus": null,
    "seven_day_sonnet": { "utilization": 2.0, "resets_at": "2026-03-28T23:00:01.060459+00:00" },
    "seven_day_cowork": null,
    "iguana_necktie": null,
    "extra_usage": { "is_enabled": true, "monthly_limit": 5000, "used_credits": 0.0, "utilization": null }
}
```

Non-null entries with a `utilization` field are displayed. `extra_usage` is excluded per spec. Unknown future keys with the same `{ utilization, resets_at }` shape are auto-displayed.

**Credentials file:** `~/.claude/.credentials.json` — OAuth token at path `claudeAiOauth.accessToken`.

---

## File Map

```
claude-usage-tray/
├── ClaudeUsageTray.slnx
├── src/
│   └── ClaudeUsageTray/
│       ├── ClaudeUsageTray.csproj
│       ├── AssemblyInfo.cs
│       ├── App.xaml
│       ├── App.xaml.cs
│       ├── Models/
│       │   └── UsageData.cs              # UsageCategory + UsageResponse models
│       ├── Services/
│       │   ├── IUsageService.cs           # Interface for fetching usage
│       │   ├── CredentialService.cs       # Reads OAuth token from ~/.claude/.credentials.json
│       │   └── UsageService.cs            # Calls Anthropic OAuth usage endpoint
│       ├── ViewModels/
│       │   ├── ViewModelBase.cs           # INotifyPropertyChanged base
│       │   ├── RelayCommand.cs            # ICommand implementation
│       │   └── UsageViewModel.cs          # Popup state, refresh logic, display formatting
│       ├── Views/
│       │   └── UsagePopup.xaml/.xaml.cs   # Borderless popup window
│       ├── Converters/
│       │   └── UtilizationColorConverter.cs  # Green/yellow/red based on %
│       ├── Resources/
│       │   └── DarkTheme.xaml             # Dark theme resource dictionary
│       └── Assets/
│           └── icon.ico                   # Tray icon
├── tests/
│   └── ClaudeUsageTray.Tests/
│       ├── ClaudeUsageTray.Tests.csproj
│       ├── CredentialServiceTests.cs
│       └── UsageServiceTests.cs
```

---

### Task 1: Project Scaffold

**Files:**
- Create: `ClaudeUsageTray.slnx`
- Create: `src/ClaudeUsageTray/ClaudeUsageTray.csproj`
- Create: `src/ClaudeUsageTray/AssemblyInfo.cs`
- Create: `tests/ClaudeUsageTray.Tests/ClaudeUsageTray.Tests.csproj`

- [ ] **Step 1: Create solution file**

Create `ClaudeUsageTray.slnx`:

```xml
<Solution>
  <Folder Name="/src/">
    <Project Path="src/ClaudeUsageTray/ClaudeUsageTray.csproj" />
  </Folder>
  <Folder Name="/tests/">
    <Project Path="tests/ClaudeUsageTray.Tests/ClaudeUsageTray.Tests.csproj" />
  </Folder>
</Solution>
```

- [ ] **Step 2: Create main project file**

Create `src/ClaudeUsageTray/ClaudeUsageTray.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0-windows10.0.19041</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <UseWPF>true</UseWPF>
    <EnableWindowsTargeting>true</EnableWindowsTargeting>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="H.NotifyIcon.Wpf" Version="2.4.1" />
  </ItemGroup>

  <ItemGroup>
    <Resource Include="Assets\icon.ico" />
  </ItemGroup>

</Project>
```

- [ ] **Step 3: Create AssemblyInfo.cs**

Create `src/ClaudeUsageTray/AssemblyInfo.cs`:

```csharp
using System.Windows;

[assembly:ThemeInfo(
    ResourceDictionaryLocation.None,
    ResourceDictionaryLocation.SourceAssembly
)]
```

- [ ] **Step 4: Create test project file**

Create `tests/ClaudeUsageTray.Tests/ClaudeUsageTray.Tests.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net8.0-windows10.0.19041</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <EnableWindowsTargeting>true</EnableWindowsTargeting>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="coverlet.collector" Version="6.0.0" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.8.0" />
    <PackageReference Include="Moq" Version="4.20.72" />
    <PackageReference Include="xunit" Version="2.5.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.5.3" />
  </ItemGroup>

  <ItemGroup>
    <Using Include="Xunit" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\..\src\ClaudeUsageTray\ClaudeUsageTray.csproj" />
  </ItemGroup>

</Project>
```

- [ ] **Step 5: Create placeholder icon**

Copy icon from StockTracker as a temporary placeholder:

```bash
mkdir -p src/ClaudeUsageTray/Assets
cp /home/reike/projects/StockTracker/src/StockTracker/Assets/icon.ico src/ClaudeUsageTray/Assets/icon.ico
```

- [ ] **Step 6: Verify build**

```bash
cd /home/reike/projects/claude-usage-tray
dotnet restore
dotnet build
```

Expected: Build succeeds (with warnings about missing App.xaml — that's fine, added next task).

- [ ] **Step 7: Commit**

```bash
git add -A
git commit -m "scaffold: project structure with solution, main project, and test project"
```

---

### Task 2: Models

**Files:**
- Create: `src/ClaudeUsageTray/Models/UsageData.cs`

- [ ] **Step 1: Create UsageData models**

Create `src/ClaudeUsageTray/Models/UsageData.cs`:

```csharp
namespace ClaudeUsageTray.Models;

/// <summary>
/// A single usage category (e.g., five_hour, seven_day, seven_day_sonnet).
/// </summary>
public sealed class UsageCategory
{
    public double Utilization { get; init; }
    public DateTimeOffset ResetsAt { get; init; }
}

/// <summary>
/// Parsed result from the usage API. Contains only the non-null categories
/// that have utilization data, keyed by their API field name.
/// </summary>
public sealed class UsageResponse
{
    public Dictionary<string, UsageCategory> Categories { get; init; } = new();
}
```

- [ ] **Step 2: Verify build**

```bash
dotnet build src/ClaudeUsageTray/
```

Expected: Build succeeds.

- [ ] **Step 3: Commit**

```bash
git add src/ClaudeUsageTray/Models/UsageData.cs
git commit -m "feat: add UsageCategory and UsageResponse models"
```

---

### Task 3: CredentialService (TDD)

**Files:**
- Create: `src/ClaudeUsageTray/Services/CredentialService.cs`
- Create: `tests/ClaudeUsageTray.Tests/CredentialServiceTests.cs`

- [ ] **Step 1: Write failing tests**

Create `tests/ClaudeUsageTray.Tests/CredentialServiceTests.cs`:

```csharp
using ClaudeUsageTray.Services;

namespace ClaudeUsageTray.Tests;

public class CredentialServiceTests : IDisposable
{
    private readonly string _tempDir;

    public CredentialServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"claude-test-{Guid.NewGuid()}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, true);
    }

    [Fact]
    public void GetAccessToken_ValidFile_ReturnsToken()
    {
        var json = """
        {
            "claudeAiOauth": {
                "accessToken": "sk-ant-oat01-test-token-123",
                "refreshToken": "sk-ant-ort01-refresh",
                "expiresAt": 9999999999999
            }
        }
        """;
        File.WriteAllText(Path.Combine(_tempDir, ".credentials.json"), json);

        var service = new CredentialService(_tempDir);
        var token = service.GetAccessToken();

        Assert.Equal("sk-ant-oat01-test-token-123", token);
    }

    [Fact]
    public void GetAccessToken_MissingFile_ReturnsNull()
    {
        var service = new CredentialService(_tempDir);
        var token = service.GetAccessToken();

        Assert.Null(token);
    }

    [Fact]
    public void GetAccessToken_MalformedJson_ReturnsNull()
    {
        File.WriteAllText(Path.Combine(_tempDir, ".credentials.json"), "not json{{{");

        var service = new CredentialService(_tempDir);
        var token = service.GetAccessToken();

        Assert.Null(token);
    }

    [Fact]
    public void GetAccessToken_MissingOAuthSection_ReturnsNull()
    {
        File.WriteAllText(Path.Combine(_tempDir, ".credentials.json"), """{ "other": {} }""");

        var service = new CredentialService(_tempDir);
        var token = service.GetAccessToken();

        Assert.Null(token);
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

```bash
dotnet test tests/ClaudeUsageTray.Tests/ --filter "CredentialServiceTests"
```

Expected: Build error — `CredentialService` does not exist.

- [ ] **Step 3: Implement CredentialService**

Create `src/ClaudeUsageTray/Services/CredentialService.cs`:

```csharp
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
```

- [ ] **Step 4: Run tests to verify they pass**

```bash
dotnet test tests/ClaudeUsageTray.Tests/ --filter "CredentialServiceTests"
```

Expected: All 4 tests pass.

- [ ] **Step 5: Commit**

```bash
git add src/ClaudeUsageTray/Services/CredentialService.cs tests/ClaudeUsageTray.Tests/CredentialServiceTests.cs
git commit -m "feat: add CredentialService with tests for reading OAuth token"
```

---

### Task 4: UsageService (TDD)

**Files:**
- Create: `src/ClaudeUsageTray/Services/IUsageService.cs`
- Create: `src/ClaudeUsageTray/Services/UsageService.cs`
- Create: `tests/ClaudeUsageTray.Tests/UsageServiceTests.cs`

- [ ] **Step 1: Create service interface**

Create `src/ClaudeUsageTray/Services/IUsageService.cs`:

```csharp
using ClaudeUsageTray.Models;

namespace ClaudeUsageTray.Services;

public interface IUsageService
{
    Task<UsageResponse> GetUsageAsync();
}
```

- [ ] **Step 2: Write failing tests**

Create `tests/ClaudeUsageTray.Tests/UsageServiceTests.cs`:

```csharp
using System.Net;
using System.Text;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;
using Moq;
using Moq.Protected;

namespace ClaudeUsageTray.Tests;

public class UsageServiceTests
{
    private static HttpClient CreateMockHttpClient(string responseJson, HttpStatusCode status = HttpStatusCode.OK)
    {
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = status,
                Content = new StringContent(responseJson, Encoding.UTF8, "application/json")
            });
        return new HttpClient(handler.Object);
    }

    private const string FullResponse = """
    {
        "five_hour": { "utilization": 8.0, "resets_at": "2026-03-28T03:00:00.060433+00:00" },
        "seven_day": { "utilization": 1.0, "resets_at": "2026-04-03T22:00:00.060451+00:00" },
        "seven_day_oauth_apps": null,
        "seven_day_opus": null,
        "seven_day_sonnet": { "utilization": 2.0, "resets_at": "2026-03-28T23:00:01.060459+00:00" },
        "seven_day_cowork": null,
        "iguana_necktie": null,
        "extra_usage": { "is_enabled": true, "monthly_limit": 5000, "used_credits": 0.0, "utilization": null }
    }
    """;

    [Fact]
    public async Task GetUsageAsync_ParsesNonNullCategories()
    {
        var client = CreateMockHttpClient(FullResponse);
        var service = new UsageService(client, "test-token");

        var result = await service.GetUsageAsync();

        Assert.Equal(3, result.Categories.Count);
        Assert.True(result.Categories.ContainsKey("five_hour"));
        Assert.True(result.Categories.ContainsKey("seven_day"));
        Assert.True(result.Categories.ContainsKey("seven_day_sonnet"));
    }

    [Fact]
    public async Task GetUsageAsync_ParsesUtilizationValues()
    {
        var client = CreateMockHttpClient(FullResponse);
        var service = new UsageService(client, "test-token");

        var result = await service.GetUsageAsync();

        Assert.Equal(8.0, result.Categories["five_hour"].Utilization);
        Assert.Equal(1.0, result.Categories["seven_day"].Utilization);
        Assert.Equal(2.0, result.Categories["seven_day_sonnet"].Utilization);
    }

    [Fact]
    public async Task GetUsageAsync_ParsesResetTimes()
    {
        var client = CreateMockHttpClient(FullResponse);
        var service = new UsageService(client, "test-token");

        var result = await service.GetUsageAsync();

        Assert.Equal(2026, result.Categories["five_hour"].ResetsAt.Year);
        Assert.Equal(3, result.Categories["five_hour"].ResetsAt.Month);
        Assert.Equal(28, result.Categories["five_hour"].ResetsAt.Day);
    }

    [Fact]
    public async Task GetUsageAsync_ExcludesExtraUsage()
    {
        var client = CreateMockHttpClient(FullResponse);
        var service = new UsageService(client, "test-token");

        var result = await service.GetUsageAsync();

        Assert.False(result.Categories.ContainsKey("extra_usage"));
    }

    [Fact]
    public async Task GetUsageAsync_ExcludesNullEntries()
    {
        var client = CreateMockHttpClient(FullResponse);
        var service = new UsageService(client, "test-token");

        var result = await service.GetUsageAsync();

        Assert.False(result.Categories.ContainsKey("seven_day_opus"));
        Assert.False(result.Categories.ContainsKey("seven_day_oauth_apps"));
        Assert.False(result.Categories.ContainsKey("seven_day_cowork"));
        Assert.False(result.Categories.ContainsKey("iguana_necktie"));
    }

    [Fact]
    public async Task GetUsageAsync_NetworkError_ThrowsHttpRequestException()
    {
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Network error"));
        var client = new HttpClient(handler.Object);
        var service = new UsageService(client, "test-token");

        await Assert.ThrowsAsync<HttpRequestException>(() => service.GetUsageAsync());
    }

    [Fact]
    public async Task GetUsageAsync_401_ThrowsHttpRequestException()
    {
        var client = CreateMockHttpClient("{}", HttpStatusCode.Unauthorized);
        var service = new UsageService(client, "bad-token");

        await Assert.ThrowsAsync<HttpRequestException>(() => service.GetUsageAsync());
    }

    [Fact]
    public async Task GetUsageAsync_SetsAuthHeader()
    {
        HttpRequestMessage? capturedRequest = null;
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((req, _) => capturedRequest = req)
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("{}", Encoding.UTF8, "application/json")
            });
        var client = new HttpClient(handler.Object);
        var service = new UsageService(client, "my-token-123");

        await service.GetUsageAsync();

        Assert.NotNull(capturedRequest);
        Assert.Equal("Bearer", capturedRequest!.Headers.Authorization?.Scheme);
        Assert.Equal("my-token-123", capturedRequest.Headers.Authorization?.Parameter);
    }
}
```

- [ ] **Step 3: Run tests to verify they fail**

```bash
dotnet test tests/ClaudeUsageTray.Tests/ --filter "UsageServiceTests"
```

Expected: Build error — `UsageService` does not exist.

- [ ] **Step 4: Implement UsageService**

Create `src/ClaudeUsageTray/Services/UsageService.cs`:

```csharp
using System.Net.Http.Headers;
using System.Text.Json;
using ClaudeUsageTray.Models;

namespace ClaudeUsageTray.Services;

public class UsageService : IUsageService
{
    private static readonly Uri UsageEndpoint = new("https://api.anthropic.com/api/oauth/usage");

    private static readonly HashSet<string> ExcludedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "extra_usage"
    };

    private readonly HttpClient _httpClient;
    private readonly string _accessToken;

    public UsageService(HttpClient httpClient, string accessToken)
    {
        _httpClient = httpClient;
        _accessToken = accessToken;
    }

    public async Task<UsageResponse> GetUsageAsync()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, UsageEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        request.Headers.Add("anthropic-beta", "oauth-2025-04-20");

        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);

        var categories = new Dictionary<string, UsageCategory>();

        foreach (var prop in doc.RootElement.EnumerateObject())
        {
            if (ExcludedKeys.Contains(prop.Name))
                continue;

            if (prop.Value.ValueKind != JsonValueKind.Object)
                continue;

            if (!prop.Value.TryGetProperty("utilization", out var utilProp) ||
                utilProp.ValueKind != JsonValueKind.Number)
                continue;

            if (!prop.Value.TryGetProperty("resets_at", out var resetsProp) ||
                resetsProp.ValueKind != JsonValueKind.String)
                continue;

            if (!DateTimeOffset.TryParse(resetsProp.GetString(), out var resetsAt))
                continue;

            categories[prop.Name] = new UsageCategory
            {
                Utilization = utilProp.GetDouble(),
                ResetsAt = resetsAt
            };
        }

        return new UsageResponse { Categories = categories };
    }
}
```

- [ ] **Step 5: Run tests to verify they pass**

```bash
dotnet test tests/ClaudeUsageTray.Tests/ --filter "UsageServiceTests"
```

Expected: All 8 tests pass.

- [ ] **Step 6: Commit**

```bash
git add src/ClaudeUsageTray/Services/IUsageService.cs src/ClaudeUsageTray/Services/UsageService.cs tests/ClaudeUsageTray.Tests/UsageServiceTests.cs
git commit -m "feat: add UsageService with tests for calling OAuth usage endpoint"
```

---

### Task 5: ViewModelBase and RelayCommand

**Files:**
- Create: `src/ClaudeUsageTray/ViewModels/ViewModelBase.cs`
- Create: `src/ClaudeUsageTray/ViewModels/RelayCommand.cs`

- [ ] **Step 1: Create ViewModelBase**

Create `src/ClaudeUsageTray/ViewModels/ViewModelBase.cs`:

```csharp
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ClaudeUsageTray.ViewModels;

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

- [ ] **Step 2: Create RelayCommand**

Create `src/ClaudeUsageTray/ViewModels/RelayCommand.cs`:

```csharp
using System.Windows.Input;

namespace ClaudeUsageTray.ViewModels;

public class RelayCommand : ICommand
{
    private readonly Action _execute;
    private readonly Func<bool>? _canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

    public void Execute(object? parameter) => _execute();
}
```

- [ ] **Step 3: Verify build**

```bash
dotnet build src/ClaudeUsageTray/
```

Expected: Build succeeds.

- [ ] **Step 4: Commit**

```bash
git add src/ClaudeUsageTray/ViewModels/ViewModelBase.cs src/ClaudeUsageTray/ViewModels/RelayCommand.cs
git commit -m "feat: add ViewModelBase and RelayCommand infrastructure"
```

---

### Task 6: UsageViewModel

**Files:**
- Create: `src/ClaudeUsageTray/ViewModels/UsageViewModel.cs`

The ViewModel holds the popup state: a list of display items, status text, and the refresh command.

- [ ] **Step 1: Create UsageViewModel**

Create `src/ClaudeUsageTray/ViewModels/UsageViewModel.cs`:

```csharp
using System.Collections.ObjectModel;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;

namespace ClaudeUsageTray.ViewModels;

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

    // Display order: five_hour first, then seven_day, then alphabetical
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
        RefreshCommand = new RelayCommand(async () => await RefreshAsync());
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

            // Add known keys in display order, then any unknown keys alphabetically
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

        // Unknown future key: convert snake_case to Title Case
        return string.Join(" ", key.Split('_')
            .Select(w => char.ToUpper(w[0]) + w[1..]));
    }

    private static string FormatResetTime(string key, DateTimeOffset resetsAt)
    {
        var remaining = resetsAt - DateTimeOffset.Now;

        if (key == "five_hour")
        {
            if (remaining.TotalMinutes < 1)
                return "Resets in < 1 minute";
            if (remaining.TotalHours < 1)
                return $"Resets in {(int)remaining.TotalMinutes}m";
            return $"Resets in {(int)remaining.TotalHours}h {remaining.Minutes}m";
        }

        // Weekly categories: show day and time
        var local = resetsAt.ToLocalTime();
        return $"Resets {local:ddd h:mm tt}";
    }
}
```

- [ ] **Step 2: Verify build**

```bash
dotnet build src/ClaudeUsageTray/
```

Expected: Build succeeds.

- [ ] **Step 3: Commit**

```bash
git add src/ClaudeUsageTray/ViewModels/UsageViewModel.cs
git commit -m "feat: add UsageViewModel with display formatting and refresh logic"
```

---

### Task 7: Dark Theme and UtilizationColorConverter

**Files:**
- Create: `src/ClaudeUsageTray/Resources/DarkTheme.xaml`
- Create: `src/ClaudeUsageTray/Converters/UtilizationColorConverter.cs`

- [ ] **Step 1: Create DarkTheme.xaml**

Create `src/ClaudeUsageTray/Resources/DarkTheme.xaml`:

```xml
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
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

    <Style TargetType="Window">
        <Setter Property="Background" Value="{StaticResource BackgroundBrush}"/>
        <Setter Property="Foreground" Value="{StaticResource TextBrush}"/>
    </Style>

    <Style TargetType="Button">
        <Setter Property="Background" Value="{StaticResource SurfaceBrush}"/>
        <Setter Property="Foreground" Value="{StaticResource TextBrush}"/>
        <Setter Property="BorderBrush" Value="{StaticResource BorderBrush}"/>
        <Setter Property="Padding" Value="12,4"/>
        <Setter Property="Cursor" Value="Hand"/>
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="Button">
                    <Border Background="{TemplateBinding Background}"
                            BorderBrush="{TemplateBinding BorderBrush}"
                            BorderThickness="1" CornerRadius="4"
                            Padding="{TemplateBinding Padding}">
                        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter Property="Background">
                                <Setter.Value>
                                    <SolidColorBrush Color="#FF3A3A5A"/>
                                </Setter.Value>
                            </Setter>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType="ContextMenu">
        <Setter Property="SnapsToDevicePixels" Value="True"/>
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="ContextMenu">
                    <Border Background="#2D2D44" BorderBrush="#3A3A5A" BorderThickness="1" CornerRadius="4" Padding="2">
                        <StackPanel IsItemsHost="True" KeyboardNavigation.DirectionalNavigation="Cycle"/>
                    </Border>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType="MenuItem">
        <Setter Property="Foreground" Value="#E0E0E0"/>
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="MenuItem">
                    <Border x:Name="Bd" Background="Transparent" Padding="12,7">
                        <TextBlock Text="{TemplateBinding Header}" Foreground="{TemplateBinding Foreground}" FontSize="13"/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsHighlighted" Value="True">
                            <Setter TargetName="Bd" Property="Background" Value="#3A3A5A"/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType="Separator">
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="Separator">
                    <Border Background="#3A3A5A" Height="1" Margin="8,2"/>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

</ResourceDictionary>
```

- [ ] **Step 2: Create UtilizationColorConverter**

Create `src/ClaudeUsageTray/Converters/UtilizationColorConverter.cs`:

```csharp
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace ClaudeUsageTray.Converters;

/// <summary>
/// Converts a utilization percentage (0-100) to a color:
/// 0-60% green, 60-85% yellow, 85%+ red.
/// </summary>
public class UtilizationColorConverter : IValueConverter
{
    private static readonly SolidColorBrush Green = new(Color.FromRgb(0x4C, 0xAF, 0x50));
    private static readonly SolidColorBrush Yellow = new(Color.FromRgb(0xFF, 0xC1, 0x07));
    private static readonly SolidColorBrush Red = new(Color.FromRgb(0xF4, 0x43, 0x36));

    static UtilizationColorConverter()
    {
        Green.Freeze();
        Yellow.Freeze();
        Red.Freeze();
    }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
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

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
```

- [ ] **Step 3: Verify build**

```bash
dotnet build src/ClaudeUsageTray/
```

Expected: Build succeeds.

- [ ] **Step 4: Commit**

```bash
git add src/ClaudeUsageTray/Resources/DarkTheme.xaml src/ClaudeUsageTray/Converters/UtilizationColorConverter.cs
git commit -m "feat: add dark theme and utilization color converter"
```

---

### Task 8: UsagePopup View

**Files:**
- Create: `src/ClaudeUsageTray/Views/UsagePopup.xaml`
- Create: `src/ClaudeUsageTray/Views/UsagePopup.xaml.cs`

- [ ] **Step 1: Create UsagePopup.xaml**

Create `src/ClaudeUsageTray/Views/UsagePopup.xaml`:

```xml
<Window x:Class="ClaudeUsageTray.Views.UsagePopup"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:converters="clr-namespace:ClaudeUsageTray.Converters"
        WindowStyle="None"
        AllowsTransparency="True"
        ResizeMode="NoResize"
        ShowInTaskbar="False"
        Topmost="True"
        SizeToContent="WidthAndHeight"
        MinWidth="300"
        Background="Transparent">

    <Window.Resources>
        <converters:UtilizationColorConverter x:Key="UtilizationColor"/>
    </Window.Resources>

    <Border Background="{StaticResource BackgroundBrush}"
            BorderBrush="{StaticResource BorderBrush}"
            BorderThickness="1"
            CornerRadius="8"
            Padding="16"
            Margin="4">
        <Border.Effect>
            <DropShadowEffect BlurRadius="12" ShadowDepth="2" Opacity="0.4"/>
        </Border.Effect>

        <StackPanel>
            <!-- Title -->
            <TextBlock Text="Claude Usage"
                       Foreground="{StaticResource TextBrush}"
                       FontSize="15" FontWeight="SemiBold"
                       Margin="0,0,0,12"/>

            <!-- Error message -->
            <TextBlock Text="{Binding ErrorMessage}"
                       Foreground="{StaticResource NegativeBrush}"
                       FontSize="12"
                       TextWrapping="Wrap"
                       MaxWidth="280"
                       Margin="0,0,0,8"
                       Visibility="{Binding ErrorMessage, Converter={StaticResource NullToCollapsed}}"/>

            <!-- Usage categories -->
            <ItemsControl ItemsSource="{Binding Categories}">
                <ItemsControl.ItemTemplate>
                    <DataTemplate>
                        <StackPanel Margin="0,0,0,12">
                            <!-- Label and percentage -->
                            <DockPanel Margin="0,0,0,4">
                                <TextBlock Text="{Binding Label}"
                                           Foreground="{StaticResource TextBrush}"
                                           FontSize="13"
                                           DockPanel.Dock="Left"/>
                                <TextBlock Foreground="{Binding Utilization, Converter={StaticResource UtilizationColor}}"
                                           FontSize="13" FontWeight="SemiBold"
                                           HorizontalAlignment="Right">
                                    <TextBlock.Text>
                                        <Binding Path="Utilization" StringFormat="{}{0:F0}%"/>
                                    </TextBlock.Text>
                                </TextBlock>
                            </DockPanel>

                            <!-- Progress bar -->
                            <Grid Height="6">
                                <Border Background="{StaticResource ProgressTrackBrush}"
                                        CornerRadius="3"/>
                                <Border CornerRadius="3"
                                        HorizontalAlignment="Left"
                                        Background="{Binding Utilization, Converter={StaticResource UtilizationColor}}">
                                    <Border.Width>
                                        <MultiBinding Converter="{StaticResource PercentToWidth}">
                                            <Binding Path="Utilization"/>
                                            <Binding Path="ActualWidth" RelativeSource="{RelativeSource AncestorType=Grid}"/>
                                        </MultiBinding>
                                    </Border.Width>
                                </Border>
                            </Grid>

                            <!-- Reset time -->
                            <TextBlock Text="{Binding ResetText}"
                                       Foreground="{StaticResource TextSecondaryBrush}"
                                       FontSize="11"
                                       Margin="0,3,0,0"/>
                        </StackPanel>
                    </DataTemplate>
                </ItemsControl.ItemTemplate>
            </ItemsControl>

            <!-- Footer: status + refresh -->
            <DockPanel Margin="0,4,0,0">
                <TextBlock Text="{Binding StatusText}"
                           Foreground="{StaticResource TextSecondaryBrush}"
                           FontSize="11"
                           VerticalAlignment="Center"
                           DockPanel.Dock="Left"/>
                <Button Content="Refresh"
                        Command="{Binding RefreshCommand}"
                        FontSize="11"
                        Padding="8,3"
                        HorizontalAlignment="Right"/>
            </DockPanel>
        </StackPanel>
    </Border>
</Window>
```

- [ ] **Step 2: Create UsagePopup.xaml.cs**

Create `src/ClaudeUsageTray/Views/UsagePopup.xaml.cs`:

```csharp
using System.Windows;
using System.Windows.Input;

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
        // Position above the taskbar, near the tray icon area
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Right - ActualWidth - 8;
        Top = workArea.Bottom - ActualHeight - 8;
        Show();
        Activate();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        // After first layout, reposition correctly
        SizeChanged += (_, _) =>
        {
            var workArea = SystemParameters.WorkArea;
            Left = workArea.Right - Width - 8;
            Top = workArea.Bottom - Height - 8;
        };
    }
}
```

- [ ] **Step 3: Create the two multi-value converters needed by the XAML**

We need a `NullToCollapsedConverter` and a `PercentToWidthConverter`. Add them to the converters folder.

Create `src/ClaudeUsageTray/Converters/NullToCollapsedConverter.cs`:

```csharp
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace ClaudeUsageTray.Converters;

public class NullToCollapsedConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is null or "" ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
```

Create `src/ClaudeUsageTray/Converters/PercentToWidthConverter.cs`:

```csharp
using System.Globalization;
using System.Windows.Data;

namespace ClaudeUsageTray.Converters;

/// <summary>
/// Converts (utilization%, containerWidth) → pixel width for the progress bar fill.
/// </summary>
public class PercentToWidthConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length == 2 &&
            values[0] is double percent &&
            values[1] is double containerWidth)
        {
            return Math.Max(0, Math.Min(containerWidth, containerWidth * percent / 100.0));
        }
        return 0.0;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
```

- [ ] **Step 4: Verify build**

```bash
dotnet build src/ClaudeUsageTray/
```

Expected: Build error — App.xaml doesn't exist yet. That's fine, we add it in the next task.

- [ ] **Step 5: Commit**

```bash
git add src/ClaudeUsageTray/Views/ src/ClaudeUsageTray/Converters/NullToCollapsedConverter.cs src/ClaudeUsageTray/Converters/PercentToWidthConverter.cs
git commit -m "feat: add UsagePopup view with progress bars and converters"
```

---

### Task 9: App.xaml, App.xaml.cs, and Tray Integration

**Files:**
- Create: `src/ClaudeUsageTray/App.xaml`
- Create: `src/ClaudeUsageTray/App.xaml.cs`

- [ ] **Step 1: Create App.xaml**

Create `src/ClaudeUsageTray/App.xaml`:

```xml
<Application x:Class="ClaudeUsageTray.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:converters="clr-namespace:ClaudeUsageTray.Converters"
             ShutdownMode="OnExplicitShutdown">
    <Application.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <ResourceDictionary Source="Resources/DarkTheme.xaml"/>
            </ResourceDictionary.MergedDictionaries>

            <converters:UtilizationColorConverter x:Key="UtilizationColor"/>
            <converters:NullToCollapsedConverter x:Key="NullToCollapsed"/>
            <converters:PercentToWidthConverter x:Key="PercentToWidth"/>
        </ResourceDictionary>
    </Application.Resources>
</Application>
```

Note: `ShutdownMode="OnExplicitShutdown"` is critical — the app has no main window, only a tray icon. Without this, WPF would shut down when the popup hides.

- [ ] **Step 2: Create App.xaml.cs**

Create `src/ClaudeUsageTray/App.xaml.cs`:

```csharp
using System.Net.Http;
using System.Windows;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.ViewModels;
using ClaudeUsageTray.Views;
using H.NotifyIcon;

namespace ClaudeUsageTray;

public partial class App : Application
{
    private TaskbarIcon? _trayIcon;
    private UsagePopup? _popup;
    private UsageViewModel? _viewModel;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var credentialService = new CredentialService();
        var token = credentialService.GetAccessToken();

        var httpClient = new HttpClient();
        IUsageService usageService;

        if (token is not null)
        {
            usageService = new UsageService(httpClient, token);
        }
        else
        {
            // Will show auth error in the popup
            usageService = new UsageService(httpClient, "");
        }

        _viewModel = new UsageViewModel(usageService);
        _popup = new UsagePopup { DataContext = _viewModel };

        _trayIcon = new TaskbarIcon
        {
            IconSource = new System.Windows.Media.Imaging.BitmapImage(
                new Uri("pack://application:,,,/Assets/icon.ico")),
            ToolTipText = "Claude Usage",
            ContextMenu = CreateContextMenu()
        };

        _trayIcon.TrayLeftMouseDown += async (_, _) => await TogglePopup();
    }

    private System.Windows.Controls.ContextMenu CreateContextMenu()
    {
        var menu = new System.Windows.Controls.ContextMenu();

        var showItem = new System.Windows.Controls.MenuItem { Header = "Show Usage" };
        showItem.Click += async (_, _) => await TogglePopup();
        menu.Items.Add(showItem);

        menu.Items.Add(new System.Windows.Controls.Separator());

        var quitItem = new System.Windows.Controls.MenuItem { Header = "Quit" };
        quitItem.Click += (_, _) =>
        {
            _trayIcon?.Dispose();
            Shutdown();
        };
        menu.Items.Add(quitItem);

        return menu;
    }

    private async Task TogglePopup()
    {
        if (_popup is null || _viewModel is null) return;

        if (_popup.IsVisible)
        {
            _popup.Hide();
        }
        else
        {
            _viewModel.UpdateStatusText();
            _popup.ShowAtTray();
            await _viewModel.RefreshAsync();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        base.OnExit(e);
    }
}
```

- [ ] **Step 3: Build the full solution**

```bash
cd /home/reike/projects/claude-usage-tray
dotnet build
```

Expected: Build succeeds.

- [ ] **Step 4: Run all tests**

```bash
dotnet test
```

Expected: All 12 tests pass (4 credential + 8 usage service).

- [ ] **Step 5: Commit**

```bash
git add src/ClaudeUsageTray/App.xaml src/ClaudeUsageTray/App.xaml.cs
git commit -m "feat: add App startup with tray icon and popup toggle"
```

---

### Task 10: Manual Testing and Polish

- [ ] **Step 1: Run the app**

```bash
cd /home/reike/projects/claude-usage-tray
dotnet run --project src/ClaudeUsageTray/
```

Verify:
- Tray icon appears in the system tray
- Left-clicking shows the popup with usage data
- Progress bars display with correct colors
- Reset times display correctly (hours/minutes for session, day/time for weekly)
- "Updated just now" appears after fetch
- Clicking outside the popup dismisses it
- Escape key dismisses the popup
- Right-click shows context menu with "Show Usage" and "Quit"
- "Quit" exits the app cleanly

- [ ] **Step 2: Fix any visual issues found during testing**

Common things to check:
- Popup positioning (should appear above taskbar, near tray)
- Progress bar width calculation (should fill proportionally)
- Text sizing and spacing
- Dark theme consistency

- [ ] **Step 3: Final commit**

```bash
git add -A
git commit -m "polish: visual adjustments from manual testing"
```

(Skip this commit if no changes were needed.)
