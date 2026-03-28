using ClaudeUsageTray.Core.Models;

namespace ClaudeUsageTray.Core.Services;

public interface IUsageService
{
    Task<UsageResponse> GetUsageAsync();
}
