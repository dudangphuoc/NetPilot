namespace Copilot.Modules.Tasks.Comments;

public sealed record CommentDetailRow(Guid Id, Guid ItemId, Guid? AuthorPersonId, Guid? AuthorUserId, string Body, string Source, string? ExternalId,
    DateTimeOffset At, DateTimeOffset? EditedAt, DateTimeOffset? DeletedAt);
