using Copilot.Modules.Knowledge.Commands;
using Copilot.Modules.Knowledge.Graph;

namespace Copilot.Modules.Knowledge.Stores;

public interface IGraphIndex
{
    Task<int> MergeAsync(Guid workspaceId, Guid sourceId, IReadOnlyCollection<GraphEntity> entities, IReadOnlyCollection<GraphRelation> relations,
        CancellationToken ct);

    Task DeleteSourceAsync(Guid workspaceId, Guid sourceId, CancellationToken ct);

    Task<List<string[]>> NeighborsAsync(Guid workspaceId, IReadOnlyCollection<string> terms, CancellationToken ct);

    Task<GraphView> ViewAsync(Guid workspaceId, GraphFilter filter, CancellationToken ct);

    Task<(int Entities, int Relations)> CountsAsync(Guid workspaceId, CancellationToken ct);
}
