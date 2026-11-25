namespace Copilot.Modules.Agents.Persistence;

/// <summary>One version of an agent; Spec is the jsonb as text.</summary>
public sealed record AgentRow(Guid Id, string Key, int Version, AgentState State, string Name, string Description, string Spec,
    DateTimeOffset UpdatedAt, DateTimeOffset? PublishedAt);
