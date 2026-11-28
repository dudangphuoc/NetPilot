using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.About;

/// <summary>The workspace's profile (who the assistant is, who made it); null until one is saved.</summary>
[RequiresPermission("workspace.read")]
public sealed record GetWorkspaceProfileQuery(Guid WorkspaceId) : IQuery<WorkspaceProfile?>;

/// <summary>Handles <see cref="GetWorkspaceProfileQuery"/>.</summary>
public sealed class GetWorkspaceProfileQueryHandler(IReadSession db) : IQueryHandler<GetWorkspaceProfileQuery, WorkspaceProfile?>
{
    public async ValueTask<WorkspaceProfile?> Handle(GetWorkspaceProfileQuery q, CancellationToken ct) => await LoadAsync(db, q.WorkspaceId, ct);

    internal static async Task<WorkspaceProfile?> LoadAsync(IReadSession db, Guid workspaceId, CancellationToken ct) =>
        await db.GetWorkspaceProfileAsync(workspaceId, ct) is { } row ? new WorkspaceProfile(row, await db.ListProfileSectionsAsync(workspaceId, ct)) : null;
}
