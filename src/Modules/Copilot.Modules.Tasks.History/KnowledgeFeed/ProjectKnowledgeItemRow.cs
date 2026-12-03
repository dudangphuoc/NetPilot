namespace Copilot.Modules.Tasks.History.KnowledgeFeed;

public sealed record ProjectKnowledgeItemRow(Guid Id, string Key, string Title, string Description, string Status, bool Deleted, DateTimeOffset Stamp);
