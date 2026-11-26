namespace Copilot.Modules.Runs.Persistence;

/// <summary>A conversation; Waiting = one of its runs is suspended (approval or client tool).</summary>
public sealed record ThreadRow(Guid Id, Guid? WorkspaceId, Guid UserId, string Agent, string Title, bool Pinned, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    bool Waiting);
