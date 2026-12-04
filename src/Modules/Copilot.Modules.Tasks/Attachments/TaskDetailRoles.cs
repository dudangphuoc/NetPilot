using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Attachments;

public static class TaskDetailRoles
{
    public static async Task RequireAsync(IReadSession db, ProjectAccess access, Guid workspaceId, ProjectRole needed, CancellationToken ct)
    {
        if (await db.ProjectWorkspaceKindAsync(workspaceId, ct) != "project") throw ProjectAccess.NotFound();
        await access.RequireWorkspaceAsync(workspaceId, needed, ct);
    }

    public static async Task<bool> IsAdminAsync(IReadSession db, ICurrentUser user, Guid workspaceId, CancellationToken ct) =>
        user.IsSystem || ProjectRoles.Parse((await db.ProjectGetByWorkspaceAsync(workspaceId, user.UserId, ct))?.Role) >= ProjectRole.Admin;
}
