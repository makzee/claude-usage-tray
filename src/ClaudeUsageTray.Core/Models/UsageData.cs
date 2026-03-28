namespace ClaudeUsageTray.Core.Models;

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
