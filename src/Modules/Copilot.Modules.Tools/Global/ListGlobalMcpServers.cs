using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tools.Persistence;

namespace Copilot.Modules.Tools.Global;

[Access(AccessKind.Authenticated)]
public sealed record ListGlobalMcpServersQuery : IQuery<List<McpServerRow>>;

public sealed class ListGlobalMcpServersQueryHandler(IReadSession db, GlobalMcpAccess access) : IQueryHandler<ListGlobalMcpServersQuery, List<McpServerRow>>
{
    public async ValueTask<List<McpServerRow>> Handle(ListGlobalMcpServersQuery q, CancellationToken ct) =>
        await db.ListMcpServersAsync(await access.WorkspaceAsync(ct), ct);
}
