namespace Copilot.Modules.Agents.Persistence;

public sealed record AgentRow(Guid Id, string Key, int Version, AgentState State, string Name, string Description, string Spec,
    DateTimeOffset UpdatedAt, DateTimeOffset? PublishedAt);
