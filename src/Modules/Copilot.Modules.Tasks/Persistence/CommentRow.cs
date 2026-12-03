namespace Copilot.Modules.Tasks.Persistence;

public sealed record CommentRow(Guid Id, Guid ItemId, Guid? AuthorPersonId, string? AuthorName, string Body, string Source, string? ExternalId, DateTimeOffset At,
    string? PushError);
