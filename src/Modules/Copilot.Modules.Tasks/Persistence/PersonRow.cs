namespace Copilot.Modules.Tasks.Persistence;

public sealed record PersonRow(Guid Id, Guid? UserId, string DisplayName, string? Email, string? JiraAccountId, string? GithubLogin, DateTimeOffset UpdatedAt);
