using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Attachments;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Journal;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Comments;

[Access(AccessKind.Authenticated)]
public sealed record DeleteTaskCommentCommand(Guid WorkspaceId, Guid CommentId) : ICommand<bool>;

public sealed class DeleteTaskCommentCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectAccess access, TaskJournal journal)
    : ICommandHandler<DeleteTaskCommentCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteTaskCommentCommand c, CancellationToken ct)
    {
        await TaskDetailRoles.RequireAsync(db, access, c.WorkspaceId, ProjectRole.Write, ct);
        var comment = await db.CommentGetAsync(c.WorkspaceId, c.CommentId, ct) is { DeletedAt: null } row
            ? row : throw new NotFoundException("TASKS_COMMENT_NOT_FOUND", "No such comment");
        if (comment.Source != TaskSources.Copilot)
            throw new ForbiddenException("TASKS_COMMENT_READ_ONLY", $"Comments from {comment.Source} are read-only here");
        var person = await CommentRules.PersonAsync(db, user, c.WorkspaceId, ct);
        if (!CommentRules.IsAuthor(comment.AuthorUserId, comment.AuthorPersonId, user.UserId, person)
            && !await TaskDetailRoles.IsAdminAsync(db, user, c.WorkspaceId, ct))
            throw new ForbiddenException("TASKS_PROJECT_ROLE", "Only the author or a project admin can delete this comment");
        await db.CommentDeleteAsync(c.WorkspaceId, c.CommentId, clock.UtcNow, ct);
        await journal.CommentEditedAsync(c.WorkspaceId, comment.ItemId, comment.Id, CommentRules.PushedToJira(comment.ExternalId) ? TaskJournal.CommentDelete : null,
            ct);
        return true;
    }
}
