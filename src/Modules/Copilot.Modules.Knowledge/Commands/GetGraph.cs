using Copilot.Cqrs;
using Copilot.Modules.Knowledge.Stores;

namespace Copilot.Modules.Knowledge.Commands;

[RequiresPermission("knowledge.manage")]
public sealed record GetGraphQuery(Guid WorkspaceId, int Limit, string[] Types, string Query, Guid? SourceId, string Focus) : IQuery<GraphView>;

public sealed class GetGraphQueryHandler(IGraphIndex graph) : IQueryHandler<GetGraphQuery, GraphView>
{
    public async ValueTask<GraphView> Handle(GetGraphQuery q, CancellationToken ct) =>
        await graph.ViewAsync(q.WorkspaceId, new GraphFilter(q.Limit, q.Types, q.Query, q.SourceId, q.Focus.Trim()), ct);
}
