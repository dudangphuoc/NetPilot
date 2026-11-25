using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Providers.Persistence;

namespace Copilot.Modules.Providers.Connections;

/// <summary>Per-minute usage of one connection since a time (whoever manages the key sees what it paid for).</summary>
[Access(AccessKind.Authenticated)]
public sealed record ListUsageQuery(Guid ConnectionId, DateTimeOffset Since) : IQuery<List<UsageRow>>;

/// <summary>Handles <see cref="ListUsageQuery"/>.</summary>
public sealed class ListUsageQueryHandler(IReadSession db, ConnectionAccess access) : IQueryHandler<ListUsageQuery, List<UsageRow>>
{
    public async ValueTask<List<UsageRow>> Handle(ListUsageQuery q, CancellationToken ct)
    {
        await access.RequireManageAsync(q.ConnectionId, ct);
        return await db.ListUsageAsync(q.ConnectionId, q.Since, ct);
    }
}
