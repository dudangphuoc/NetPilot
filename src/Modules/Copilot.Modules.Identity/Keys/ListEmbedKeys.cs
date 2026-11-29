using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Keys;

[RequiresPermission("embed.manage")]
public sealed record ListEmbedKeysQuery(Guid WorkspaceId) : IQuery<List<EmbedKeyRow>>;

public sealed class ListEmbedKeysQueryHandler(IReadSession db) : IQueryHandler<ListEmbedKeysQuery, List<EmbedKeyRow>>
{
    public async ValueTask<List<EmbedKeyRow>> Handle(ListEmbedKeysQuery q, CancellationToken ct) => await db.ListEmbedKeysAsync(q.WorkspaceId, ct);
}
