using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Reports.SprintReports;

[Access(AccessKind.Authenticated)]
public sealed record SetTaskReleaseNoteCommand(Guid ItemId, string Note) : ICommand<string>;

public sealed class SetTaskReleaseNoteCommandHandler(IWriteSession db, ProjectAccess access, ICurrentUser user, IClock clock)
    : ICommandHandler<SetTaskReleaseNoteCommand, string>
{
    public async ValueTask<string> Handle(SetTaskReleaseNoteCommand c, CancellationToken ct)
    {
        var note = (c.Note ?? "").Trim();
        if (note.Length > 2000) throw new ValidationException(new Dictionary<string, string> { ["note"] = "At most 2000 characters" });
        var target = await db.ReleaseNoteTargetAsync(c.ItemId, ct);
        if (target?.ProjectId is not { } projectId) throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        var project = await access.RequireAsync(projectId, ProjectRole.Write, ct);
        if (project.WorkspaceId != target.WorkspaceId) throw new NotFoundException("TASKS_ITEM_NOT_FOUND", "No such task");
        await db.ReleaseNoteUpsertAsync(target.WorkspaceId, c.ItemId, note, user.RequireUser(), clock.UtcNow, ct);
        return note;
    }
}
