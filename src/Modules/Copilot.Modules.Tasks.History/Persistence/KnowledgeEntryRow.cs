namespace Copilot.Modules.Tasks.History.Persistence;

public sealed record KnowledgeEntryRow(Guid Id, int Revision, string Kind, string Body, Guid? AuthorPersonId, DateTimeOffset At);
