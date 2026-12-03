using Copilot.Data;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Projects;

public sealed class TaskWorkspaces(IReadSession db)
{
    public async Task<Guid[]> ListLiveAsync(CancellationToken ct) => [.. (await db.ListLiveWorkspacesAsync(ct)).Select(w => w.WorkspaceId)];
}
