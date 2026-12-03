namespace Copilot.Modules.Tasks.History.KnowledgeFeed;

public sealed record ProjectKnowledgeProjectRow(Guid WorkspaceId, Guid Id, string Key, string Name, string ShortDescription, string Readme, Guid CreatedBy,
    DateTimeOffset UpdatedAt);
