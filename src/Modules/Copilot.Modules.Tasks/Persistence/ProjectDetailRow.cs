namespace Copilot.Modules.Tasks.Persistence;

public sealed record ProjectDetailRow(Guid Id, Guid WorkspaceId, string Key, string Name, string ShortDescription, string Readme, string? DefaultRepoOwner,
    string? DefaultRepoName, string Template, Guid CreatedBy, DateTimeOffset? ClosedAt, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, string? Role);
