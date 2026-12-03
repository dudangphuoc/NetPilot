namespace Copilot.Modules.Tasks.Extensibility;

public sealed record TaskJournalChange(Guid WorkspaceId, Guid ItemId, Guid? ProjectId, string Kind, Guid EntryId, DateTimeOffset At);
