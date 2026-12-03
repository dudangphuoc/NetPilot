using System.Net;

namespace Copilot.Modules.Tasks.GitHub.Api;

public sealed class GitHubApiException(HttpStatusCode status, string message) : Exception($"GitHub {(int)status}: {message}")
{
    public HttpStatusCode Status { get; } = status;

    public string GitHubMessage { get; } = message;
}
