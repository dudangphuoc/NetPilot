using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

/// <summary>Knowledge sources with their processing state; IncludeThreads adds chat attachments.</summary>
[RequiresPermission("run.read")]
public sealed record ListSourcesQuery(Guid WorkspaceId, bool IncludeThreads) : IQuery<List<SourceRow>>;

/// <summary>Handles <see cref="ListSourcesQuery"/>.</summary>
public sealed class ListSourcesQueryHandler(IReadSession db) : IQueryHandler<ListSourcesQuery, List<SourceRow>>
{
    public async ValueTask<List<SourceRow>> Handle(ListSourcesQuery q, CancellationToken ct) => await db.ListSourcesAsync(q.WorkspaceId, q.IncludeThreads, ct);
}
