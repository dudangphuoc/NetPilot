namespace Copilot.Modules.Runs.Persistence;

public sealed record ApprovalRow(string Id, string RunId, Guid? WorkspaceId, string CallId, string Tool, string Args, string Rule, ApprovalStatus Status,
    Guid? DecidedBy, DateTimeOffset? DecidedAt, DateTimeOffset CreatedAt);
