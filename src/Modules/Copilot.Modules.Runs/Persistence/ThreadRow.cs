namespace Copilot.Modules.Runs.Persistence;

public sealed record ThreadRow(Guid Id, Guid? WorkspaceId, Guid UserId, string Agent, string Title, bool Pinned, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    bool Waiting);
