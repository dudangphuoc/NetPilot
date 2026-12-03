using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Bot;

[Access(AccessKind.Authenticated)]
public sealed record ListProjectBotJobsQuery(Guid ProjectId) : IQuery<List<BotJobRow>>;

public sealed class ListProjectBotJobsQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<ListProjectBotJobsQuery, List<BotJobRow>>
{
    public async ValueTask<List<BotJobRow>> Handle(ListProjectBotJobsQuery q, CancellationToken ct)
    {
        var p = await access.RequireAsync(q.ProjectId, ProjectRole.Admin, ct);
        return await db.BotJobListAsync(p.WorkspaceId, p.Id, ct);
    }
}
