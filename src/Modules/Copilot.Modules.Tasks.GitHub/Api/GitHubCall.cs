using System.Net;
using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.GitHub.Api;

public static class GitHubCall
{
    public static async Task<T> RunAsync<T>(Func<Task<T>> call)
    {
        try { return await call(); }
        catch (GitHubApiException e) { throw Map(e); }
        catch (HttpRequestException e) { throw new UnavailableException("TASKS_GITHUB_UNREACHABLE", $"GitHub is unreachable: {e.Message}"); }
    }

    public static AppException Map(GitHubApiException e) => e.Status switch
    {
        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => new PreconditionException("TASKS_GITHUB_ACCESS", $"GitHub refused access: {e.GitHubMessage}"),
        HttpStatusCode.NotFound => new NotFoundException("TASKS_GITHUB_NOT_FOUND", $"GitHub has no such resource or the App cannot see it: {e.GitHubMessage}"),
        _ => new UnavailableException("TASKS_GITHUB_API", $"GitHub answered {(int)e.Status}: {e.GitHubMessage}"),
    };
}
