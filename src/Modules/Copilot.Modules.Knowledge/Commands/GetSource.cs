using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Modules.Knowledge.Stores;

namespace Copilot.Modules.Knowledge.Commands;

[RequiresPermission("knowledge.manage")]
public sealed record GetSourceQuery(Guid WorkspaceId, Guid SourceId) : IQuery<SourceDetail>;

public sealed class GetSourceQueryHandler(IReadSession db, IVectorIndex vectors) : IQueryHandler<GetSourceQuery, SourceDetail>
{
    public async ValueTask<SourceDetail> Handle(GetSourceQuery q, CancellationToken ct)
    {
        var source = await db.GetSourceAsync(q.WorkspaceId, q.SourceId, ct) ?? throw new NotFoundException("KNOWLEDGE_SOURCE_NOT_FOUND", "No such source");
        var meta = new SourceMeta(source.Id, source.ThreadId, source.OwnerUserId, source.InstanceWide);
        return new SourceDetail(source, await vectors.ChunksAsync(q.WorkspaceId, meta, 300, ct));
    }
}
