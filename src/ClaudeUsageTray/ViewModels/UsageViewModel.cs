using System.Collections.ObjectModel;
using System.Net.Http;
using ClaudeUsageTray.Core.Models;
using ClaudeUsageTray.Core.Services;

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
            .Where(w => w.Length > 0)
            .Select(w => char.ToUpper(w[0]) + w[1..]));
    }

    private static string FormatResetTime(string key, DateTimeOffset resetsAt)
    {
        var remaining = resetsAt - DateTimeOffset.Now;

        if (remaining.TotalSeconds <= 0)
            return "Resetting soon";

        // Use countdown format for session, or weekly when < 24 hours away
        if (key == "five_hour" || remaining.TotalHours < 12)
        {
            if (remaining.TotalMinutes < 1)
                return "Resets in < 1 minute";
            if (remaining.TotalHours < 1)
                return $"Resets in {(int)Math.Round(remaining.TotalMinutes)}m";
            return $"Resets in {(int)remaining.TotalHours}h {remaining.Minutes}m";
        }

        // Weekly categories: show day and time, rounded to nearest minute
        var rounded = new DateTimeOffset(
            resetsAt.Year, resetsAt.Month, resetsAt.Day,
            resetsAt.Hour, resetsAt.Minute, 0, resetsAt.Offset);
        if (resetsAt.Second >= 30)
            rounded = rounded.AddMinutes(1);
        var local = rounded.ToLocalTime();
        return $"Resets {local:ddd h:mm tt}";
    }
}
