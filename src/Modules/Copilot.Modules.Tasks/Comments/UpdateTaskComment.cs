using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Attachments;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Journal;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Comments;

[Access(AccessKind.Authenticated)]
public sealed record UpdateTaskCommentCommand(Guid WorkspaceId, Guid CommentId, string Body) : ICommand<bool>;

public sealed class UpdateTaskCommentCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectAccess access, TaskJournal journal)
    : ICommandHandler<UpdateTaskCommentCommand, bool>
{
    public async ValueTask<bool> Handle(UpdateTaskCommentCommand c, CancellationToken ct)
    {
        await TaskDetailRoles.RequireAsync(db, access, c.WorkspaceId, ProjectRole.Write, ct);
        var body = c.Body.Trim();
        if (body.Length is 0 or > TaskJournal.MaxBody)
            throw new ValidationException(new Dictionary<string, string> { ["body"] = $"1–{TaskJournal.MaxBody} characters" });
        var comment = await db.CommentGetAsync(c.WorkspaceId, c.CommentId, ct) is { DeletedAt: null } row
            ? row : throw new NotFoundException("TASKS_COMMENT_NOT_FOUND", "No such comment");
        if (comment.Source != TaskSources.Copilot)
            throw new ForbiddenException("TASKS_COMMENT_READ_ONLY", $"Comments from {comment.Source} are read-only here");
        var person = await CommentRules.PersonAsync(db, user, c.WorkspaceId, ct);
        if (!CommentRules.IsAuthor(comment.AuthorUserId, comment.AuthorPersonId, user.UserId, person))
            throw new ForbiddenException("TASKS_COMMENT_NOT_AUTHOR", "Only the author can edit this comment");
        if (comment.Body == body) return false;
        await db.CommentUpdateAsync(c.WorkspaceId, c.CommentId, body, clock.UtcNow, ct);
        await journal.CommentEditedAsync(c.WorkspaceId, comment.ItemId, comment.Id, CommentRules.PushedToJira(comment.ExternalId) ? TaskJournal.CommentUpdate : null,
            ct);
        return true;
    }
}
