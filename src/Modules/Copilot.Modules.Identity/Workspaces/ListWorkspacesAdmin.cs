using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Workspaces;

/// <summary>Every live workspace with members, owners and its address (instance admins).</summary>
[Access(AccessKind.InstanceAdmin)]
public sealed record ListWorkspacesAdminQuery : IQuery<List<WorkspaceAdminRow>>;

/// <summary>Handles <see cref="ListWorkspacesAdminQuery"/>.</summary>
public sealed class ListWorkspacesAdminQueryHandler(IReadSession db) : IQueryHandler<ListWorkspacesAdminQuery, List<WorkspaceAdminRow>>
{
    public async ValueTask<List<WorkspaceAdminRow>> Handle(ListWorkspacesAdminQuery q, CancellationToken ct) => await db.ListWorkspacesAdminAsync(ct);
}
