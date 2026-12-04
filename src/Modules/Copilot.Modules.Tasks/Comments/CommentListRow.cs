namespace Copilot.Modules.Tasks.Comments;

public sealed record CommentListRow(Guid Id, Guid ItemId, Guid? AuthorPersonId, Guid? AuthorUserId, string? AuthorName, string Body, string Source,
    string? ExternalId, DateTimeOffset At, string? PushError, DateTimeOffset? EditedAt, bool Deleted);
