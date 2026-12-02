using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

[RequiresPermission("knowledge.manage")]
public sealed record GetWorkspaceStoreQuery(Guid WorkspaceId) : IQuery<WorkspaceStoreView>;

public sealed class GetWorkspaceStoreQueryHandler(IReadSession db) : IQueryHandler<GetWorkspaceStoreQuery, WorkspaceStoreView>
{
    public async ValueTask<WorkspaceStoreView> Handle(GetWorkspaceStoreQuery q, CancellationToken ct)
    {
        var status = await db.WorkspaceStoreStatusAsync(q.WorkspaceId, ct) ?? throw new NotFoundException("KNOWLEDGE_STORE_NOT_FOUND", "No vector store for this workspace");
        var quotas = await db.QuotasAsync(q.WorkspaceId, ct) ?? new QuotaRow(0, 0, null, null);
        var own = quotas.WorkspaceChunks is { } chunks ? new QuotaLimit(chunks, quotas.WorkspaceBytes ?? 0) : null;
        return new WorkspaceStoreView(status, KnowledgeQuotas.Effective(quotas), own, new QuotaLimit(quotas.DefaultChunks, quotas.DefaultBytes));
    }
}
