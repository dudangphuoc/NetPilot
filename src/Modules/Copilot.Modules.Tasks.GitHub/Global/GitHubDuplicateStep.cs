using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Global;

public sealed class GitHubDuplicateStep(IClock clock, ICurrentUser user) : IProjectDuplicateStep
{
    public bool CopiesConnection => true;

    public async Task CopyAsync(Guid sourceProjectId, Guid targetProjectId, IWriteSession db, CancellationToken ct)
    {
        var source = await db.ProjectGetAsync(sourceProjectId, null, ct);
        var target = await db.ProjectGetAsync(targetProjectId, null, ct);
        if (source is null || target is null || await db.BindingGetAsync(source.WorkspaceId, ct) is not { } binding) return;
        await db.BindingSetAsync(target.WorkspaceId, binding.Id, user.UserId, clock.UtcNow, ct);
    }
}
