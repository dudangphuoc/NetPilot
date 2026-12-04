using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Authenticated)]
public sealed record ListMyJoinRequestsQuery : IQuery<List<ProjectJoinRequestView>>;

public sealed class ListMyJoinRequestsQueryHandler(IReadSession db, ICurrentUser user, IClock clock)
    : IQueryHandler<ListMyJoinRequestsQuery, List<ProjectJoinRequestView>>
{
    public async ValueTask<List<ProjectJoinRequestView>> Handle(ListMyJoinRequestsQuery q, CancellationToken ct) =>
        await ListProjectJoinRequestsQueryHandler.ViewsAsync(db, await db.ProjectJoinRequestListMineAsync(user.RequireUser(), clock.UtcNow, ct), ct);
}
