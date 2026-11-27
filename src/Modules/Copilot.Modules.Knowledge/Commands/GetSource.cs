using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

/// <summary>One source and its first 300 chunks.</summary>
[RequiresPermission("knowledge.manage")]
public sealed record GetSourceQuery(Guid WorkspaceId, Guid SourceId) : IQuery<SourceDetail>;

/// <summary>Handles <see cref="GetSourceQuery"/>.</summary>
public sealed class GetSourceQueryHandler(IReadSession db) : IQueryHandler<GetSourceQuery, SourceDetail>
{
    public async ValueTask<SourceDetail> Handle(GetSourceQuery q, CancellationToken ct)
    {
        var source = await db.GetSourceAsync(q.WorkspaceId, q.SourceId, ct) ?? throw new NotFoundException("KNOWLEDGE_SOURCE_NOT_FOUND", "No such source");
        return new SourceDetail(source, await db.ListChunksAsync(q.WorkspaceId, q.SourceId, 300, ct));
    }
}
