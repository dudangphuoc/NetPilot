using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Knowledge.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Knowledge.Ingestion;

public sealed class KnowledgeQuotas(IServiceScopeFactory scopes)
{
    public static QuotaLimit Effective(QuotaRow row) =>
        new(row.WorkspaceChunks ?? row.DefaultChunks, row.WorkspaceBytes ?? row.DefaultBytes);

    public async Task RequireRoomAsync(Guid workspaceId, CancellationToken ct)
    {
        var (limit, usage) = await LoadAsync(workspaceId, null, ct);
        if ((limit.MaxChunks > 0 && usage.Chunks >= limit.MaxChunks) || (limit.MaxPackBytes > 0 && usage.PackBytes >= limit.MaxPackBytes))
            throw new ResourceExhaustedException("KNOWLEDGE_QUOTA",
                $"The workspace knowledge quota is used up ({usage.Chunks}/{limit.MaxChunks} chunks, {usage.PackBytes}/{limit.MaxPackBytes} pack bytes; 0 = unlimited)");
    }

    public async Task RequireChunksAsync(Guid workspaceId, Guid sourceId, int chunks, CancellationToken ct)
    {
        var (limit, usage) = await LoadAsync(workspaceId, sourceId, ct);
        if (limit.MaxChunks > 0 && usage.Chunks + chunks > limit.MaxChunks)
            throw new InvalidOperationException(
                $"KNOWLEDGE_QUOTA: this document has {chunks} chunks and the workspace already uses {usage.Chunks} of {limit.MaxChunks}");
    }

    public async Task RequirePackBytesAsync(Guid workspaceId, Guid sourceId, long bytes, CancellationToken ct)
    {
        var (limit, usage) = await LoadAsync(workspaceId, sourceId, ct);
        if (limit.MaxPackBytes > 0 && usage.PackBytes + bytes > limit.MaxPackBytes)
            throw new InvalidOperationException(
                $"KNOWLEDGE_QUOTA: this document's chunk pack has {bytes} bytes and the workspace already uses {usage.PackBytes} of {limit.MaxPackBytes}");
    }

    private async Task<(QuotaLimit Limit, UsageRow Usage)> LoadAsync(Guid workspaceId, Guid? exclude, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IReadSession>();
        var quotas = await db.QuotasAsync(workspaceId, ct) ?? new QuotaRow(0, 0, null, null);
        var usage = await db.UsageAsync(workspaceId, exclude, ct) ?? new UsageRow(0, 0);
        return (Effective(quotas), usage);
    }
}
