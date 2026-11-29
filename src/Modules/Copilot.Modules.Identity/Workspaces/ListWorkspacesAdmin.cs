using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Workspaces;

[Access(AccessKind.InstanceAdmin)]
public sealed record ListWorkspacesAdminQuery : IQuery<List<WorkspaceAdminRow>>;

public sealed class ListWorkspacesAdminQueryHandler(IReadSession db) : IQueryHandler<ListWorkspacesAdminQuery, List<WorkspaceAdminRow>>
{
    public async ValueTask<List<WorkspaceAdminRow>> Handle(ListWorkspacesAdminQuery q, CancellationToken ct) => await db.ListWorkspacesAdminAsync(ct);
}
