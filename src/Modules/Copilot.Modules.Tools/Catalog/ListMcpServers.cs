using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tools.Persistence;

namespace Copilot.Modules.Tools.Catalog;

[RequiresPermission("workspace.read")]
public sealed record ListMcpServersQuery(Guid WorkspaceId) : IQuery<List<McpServerRow>>;

public sealed class ListMcpServersQueryHandler(IReadSession db) : IQueryHandler<ListMcpServersQuery, List<McpServerRow>>
{
    public async ValueTask<List<McpServerRow>> Handle(ListMcpServersQuery q, CancellationToken ct) => await db.ListMcpServersAsync(q.WorkspaceId, ct);
}
