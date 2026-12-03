namespace Copilot.Modules.Tasks.GitHub.Settings;

public sealed record TaskGitHubConnectionTest(bool Ok, string Mode, string Account, List<string> Problems);
