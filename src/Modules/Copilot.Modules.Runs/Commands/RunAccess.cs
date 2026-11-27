using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Commands;

/// <summary>Who may see or act on a run: its own user always; others need the permission in its workspace (run.read.dev
/// is enough to read a dev-environment run), or (personal run) be instance admin. Others get RUN_NOT_FOUND.</summary>
public sealed class RunAccess(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth)
{
    public async Task<RunRow> RequireAsync(string runId, string permission, CancellationToken ct)
    {
        var run = await db.GetRunAsync(runId, ct) ?? throw NotFound();
        if (run.UserId is { } owner && owner == user.UserId) return run;
        if (run.WorkspaceId is { } ws)
        {
            var allowed = await auth.HasAsync(ws, permission, ct)
                || (permission == "run.read" && run.Environment == "dev" && await auth.HasAsync(ws, "run.read.dev", ct));
            if (!allowed) throw new ForbiddenException("IAM_PERMISSION_DENIED", $"Missing permission {permission} in this workspace");
        }
        else if (!user.IsSystem && !user.IsInstanceAdmin && (run.UserId is null || run.UserId != user.UserId)) throw NotFound();
        return run;
    }

    private static NotFoundException NotFound() => new("RUN_NOT_FOUND", "No such run");
}
