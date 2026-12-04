using Copilot.Data;
using Copilot.Modules.Tasks.Live;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Access;

public sealed class ProjectMembers(IWriteSession db, IClock clock, TaskNotifier notifier)
{
    public async Task SetAsync(ProjectDetailRow project, Guid userId, ProjectRole role, Guid? addedBy, CancellationToken ct)
    {
        var now = clock.UtcNow;
        await db.ProjectUpsertMemberAsync(project.Id, userId, ProjectRoles.Name(role), addedBy, now, ct);
        await SyncAsync(project.WorkspaceId, userId, role, ct);
        await notifier.NotifyAsync(db, project.WorkspaceId.ToString(), "", "member", ct);
    }

    public async Task RemoveAsync(ProjectDetailRow project, Guid userId, CancellationToken ct)
    {
        await db.ProjectDeleteMemberAsync(project.Id, userId, ct);
        await SyncAsync(project.WorkspaceId, userId, null, ct);
        await notifier.NotifyAsync(db, project.WorkspaceId.ToString(), "", "member", ct);
    }

    public async Task SyncAsync(Guid workspaceId, Guid userId, ProjectRole? role, CancellationToken ct)
    {
        if (role is { } r) await db.ProjectSyncWorkspaceMemberAsync(workspaceId, userId, ProjectRoles.WorkspaceRole(r), clock.UtcNow, ct);
        else await db.ProjectRemoveWorkspaceMemberAsync(workspaceId, userId, ct);
    }
}
