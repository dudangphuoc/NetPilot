namespace Copilot.Modules.Tasks.History.KnowledgeFeed;

public sealed record ProjectKnowledgeReleaseRow(Guid Id, Guid ReleaseId, string Version, string Kind, string Body, DateTimeOffset? PublishedAt);
