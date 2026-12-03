using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tools.Persistence;

namespace Copilot.Modules.Tools.Global;

[Access(AccessKind.Authenticated)]
public sealed record ListWorkspaceMcpLinksQuery(Guid WorkspaceId) : IQuery<List<Guid>>;

public sealed class ListWorkspaceMcpLinksQueryHandler(IReadSession db, GlobalMcpAccess access) : IQueryHandler<ListWorkspaceMcpLinksQuery, List<Guid>>
{
    public async ValueTask<List<Guid>> Handle(ListWorkspaceMcpLinksQuery q, CancellationToken ct)
    {
        await access.RequireProjectAdminAsync(q.WorkspaceId, ct);
        return [.. (await db.McpLinksListAsync(q.WorkspaceId, ct)).Select(l => l.McpServerId)];
    }
}
