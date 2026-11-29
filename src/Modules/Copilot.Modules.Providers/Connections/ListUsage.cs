using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Providers.Persistence;

namespace Copilot.Modules.Providers.Connections;

[Access(AccessKind.Authenticated)]
public sealed record ListUsageQuery(Guid ConnectionId, DateTimeOffset Since) : IQuery<List<UsageRow>>;

public sealed class ListUsageQueryHandler(IReadSession db, ConnectionAccess access) : IQueryHandler<ListUsageQuery, List<UsageRow>>
{
    public async ValueTask<List<UsageRow>> Handle(ListUsageQuery q, CancellationToken ct)
    {
        await access.RequireManageAsync(q.ConnectionId, ct);
        return await db.ListUsageAsync(q.ConnectionId, q.Since, ct);
    }
}
