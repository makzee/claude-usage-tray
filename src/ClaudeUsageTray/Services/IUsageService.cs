using ClaudeUsageTray.Models;

namespace ClaudeUsageTray.Services;

public interface IUsageService
{
    Task<UsageResponse> GetUsageAsync();
}
