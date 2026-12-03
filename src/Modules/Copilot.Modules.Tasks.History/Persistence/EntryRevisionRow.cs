namespace Copilot.Modules.Tasks.History.Persistence;

public sealed record EntryRevisionRow(int Revision, string Body, Guid? EditedBy, DateTimeOffset EditedAt);
