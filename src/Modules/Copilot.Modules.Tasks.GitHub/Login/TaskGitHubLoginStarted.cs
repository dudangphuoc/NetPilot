namespace Copilot.Modules.Tasks.GitHub.Login;

public sealed record TaskGitHubLoginStarted(Guid LoginId, string UserCode, string VerificationUri, int IntervalSeconds, DateTimeOffset ExpiresAt);
