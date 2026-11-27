namespace Copilot.Modules.Providers.Connectors;

/// <summary>What the user needs to approve the sign-in on github.com.</summary>
public sealed record GitHubLoginStarted(Guid LoginId, string UserCode, string VerificationUri, int IntervalSeconds, DateTimeOffset ExpiresAt);
