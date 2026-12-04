using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Tasks.Portfolio;

[Access(AccessKind.Authenticated)]
public sealed record ListMyActivityQuery(DateTimeOffset? Before, int Limit) : IQuery<List<MyActivityRow>>;

public sealed class ListMyActivityQueryHandler(IReadSession db, ICurrentUser user) : IQueryHandler<ListMyActivityQuery, List<MyActivityRow>>
{
    public async ValueTask<List<MyActivityRow>> Handle(ListMyActivityQuery q, CancellationToken ct) =>
        await db.MyActivityAsync(user.RequireUser(), q.Before, Math.Clamp(q.Limit <= 0 ? 100 : q.Limit, 1, 500), ct);
}
