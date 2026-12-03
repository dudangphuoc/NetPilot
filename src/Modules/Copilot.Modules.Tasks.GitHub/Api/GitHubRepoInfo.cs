namespace Copilot.Modules.Tasks.GitHub.Api;

public sealed record GitHubRepoInfo(string Owner, string Name, string[] AllowedMethods, bool? CanPush);
