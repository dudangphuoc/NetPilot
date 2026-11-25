namespace Copilot.Modules.Agents.Persistence;

/// <summary>An agent key with its latest published and current draft versions.</summary>
public sealed record AgentSummaryRow(string Key, string Name, int? PublishedVersion, int? DraftVersion, DateTimeOffset UpdatedAt);
