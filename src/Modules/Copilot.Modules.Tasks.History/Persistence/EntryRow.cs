namespace Copilot.Modules.Tasks.History.Persistence;

public sealed record EntryRow(Guid Id, Guid? ProjectId, Guid? ItemId, string Kind, string Ref, string Body, Guid? AuthorPersonId, Guid? AuthorUserId,
    DateTimeOffset At, bool Editable, int Revision, DateTimeOffset UpdatedAt);
