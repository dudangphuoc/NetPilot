namespace Copilot.Modules.Tasks.Jira.Persistence;

public sealed record JiraGlobalRow(Guid Id, string Name, string BaseUrl, string AuthEmail, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, int Projects);
