namespace Copilot.Modules.Tasks.GitHub.Api;

public sealed record GitHubDeviceCode(string Code, string UserCode, string VerificationUri, int IntervalSeconds, int ExpiresInSeconds);
