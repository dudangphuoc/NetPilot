namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record GitHubBindingRow(Guid Id, string Name, string Kind, DateTimeOffset UpdatedAt);
