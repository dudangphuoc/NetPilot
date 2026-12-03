namespace Copilot.Modules.Tasks.GitHub.Api;

public sealed record GitHubFile(string Path, string Status, int Additions, int Deletions);
