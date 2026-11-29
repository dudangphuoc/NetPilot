namespace Copilot.Modules.Agents.Persistence;

public sealed record AgentSummaryRow(string Key, string Name, int? PublishedVersion, int? DraftVersion, DateTimeOffset UpdatedAt);
