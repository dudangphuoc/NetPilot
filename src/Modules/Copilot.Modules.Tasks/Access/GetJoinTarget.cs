using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Authenticated)]
public sealed record GetJoinTargetQuery(string JoinCode) : IQuery<JoinTarget>;

public sealed class GetJoinTargetQueryHandler(IReadSession db, ICurrentUser user) : IQueryHandler<GetJoinTargetQuery, JoinTarget>
{
    public async ValueTask<JoinTarget> Handle(GetJoinTargetQuery q, CancellationToken ct)
    {
        var project = await FindAsync(db, q.JoinCode, user.RequireUser(), ct);
        return new JoinTarget(project.Name, project.Key);
    }

    public static async Task<ProjectDetailRow> FindAsync(IReadSession db, string? joinCode, Guid userId, CancellationToken ct)
    {
        var code = JoinCodes.Normalize(joinCode);
        var id = code.Length == 16 ? await db.ProjectJoinTargetAsync(code, ct) : null;
        return (id is { } projectId ? await db.ProjectGetAsync(projectId, userId, ct) : null)
            ?? throw new NotFoundException("TASKS_JOIN_CODE_NOT_FOUND", "No project takes requests with this code");
    }
}
