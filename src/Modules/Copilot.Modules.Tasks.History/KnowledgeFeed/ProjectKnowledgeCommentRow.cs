namespace Copilot.Modules.Tasks.History.KnowledgeFeed;

public sealed record ProjectKnowledgeCommentRow(Guid ItemId, string Author, string Body, DateTimeOffset At);
