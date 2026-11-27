using Copilot.Cqrs;
using Copilot.Modules.Knowledge.Graph;

namespace Copilot.Modules.Knowledge.Commands;

/// <summary>The workspace knowledge graph for Admin Dashboard (up to Limit edges).</summary>
[RequiresPermission("knowledge.manage")]
public sealed record GetGraphQuery(Guid WorkspaceId, int Limit) : IQuery<GraphView>;

/// <summary>Handles <see cref="GetGraphQuery"/>.</summary>
public sealed class GetGraphQueryHandler(GraphStore graph) : IQueryHandler<GetGraphQuery, GraphView>
{
    public async ValueTask<GraphView> Handle(GetGraphQuery q, CancellationToken ct)
    {
        var (entities, relations) = await graph.CountsAsync(q.WorkspaceId, ct);
        return new GraphView(await graph.EdgesAsync(q.WorkspaceId, q.Limit > 0 ? q.Limit : 300, ct), entities, relations);
    }
}
