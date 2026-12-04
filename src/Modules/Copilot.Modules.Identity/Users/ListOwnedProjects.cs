using Copilot.Cqrs;
using Copilot.Data;

namespace Copilot.Modules.Identity.Users;

[Access(AccessKind.InstanceAdmin)]
public sealed record ListOwnedProjectsQuery(Guid UserId) : IQuery<List<OffboardOwnedProjectRow>>;

public sealed class ListOwnedProjectsQueryHandler(IReadSession db) : IQueryHandler<ListOwnedProjectsQuery, List<OffboardOwnedProjectRow>>
{
    public async ValueTask<List<OffboardOwnedProjectRow>> Handle(ListOwnedProjectsQuery q, CancellationToken ct) =>
        await db.OffboardOwnedProjectsAsync(q.UserId, ct);
}
