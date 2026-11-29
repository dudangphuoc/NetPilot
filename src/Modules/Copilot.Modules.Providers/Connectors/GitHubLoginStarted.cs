namespace Copilot.Modules.Providers.Connectors;

public sealed record GitHubLoginStarted(Guid LoginId, string UserCode, string VerificationUri, int IntervalSeconds, DateTimeOffset ExpiresAt);
