using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Jira.Global;

public sealed class JiraDuplicateStep(IClock clock, ICurrentUser user) : IProjectDuplicateStep
{
    public bool CopiesConnection => true;

    public async Task CopyAsync(Guid sourceProjectId, Guid targetProjectId, IWriteSession db, CancellationToken ct)
    {
        var source = await db.ProjectGetAsync(sourceProjectId, null, ct);
        var target = await db.ProjectGetAsync(targetProjectId, null, ct);
        if (source is null || target is null) return;
        await db.DuplicateConnectionAsync(Ids.New(), source.WorkspaceId, target.WorkspaceId, user.UserId, clock.UtcNow, ct);
    }
}
