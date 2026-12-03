using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed class LayoutScope(ProjectAccess access, ICurrentUser user)
{
    public async Task<LayoutOwner> RequireAsync(Guid? projectId, ProjectRole role, CancellationToken ct)
    {
        var userId = user.RequireUser();
        return projectId is { } id ? new LayoutOwner(await access.RequireAsync(id, role, ct), userId) : new LayoutOwner(null, userId);
    }
}
