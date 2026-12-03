using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.GitHub.Persistence;

namespace Copilot.Modules.Tasks.GitHub.Global;

[Access(AccessKind.Authenticated)]
public sealed record GetProjectGitHubQuery(Guid ProjectId) : IQuery<ProjectGitHubView>;

public sealed class GetProjectGitHubQueryHandler(IReadSession db, ProjectAccess access, ICurrentUser user) : IQueryHandler<GetProjectGitHubQuery, ProjectGitHubView>
{
    public async ValueTask<ProjectGitHubView> Handle(GetProjectGitHubQuery q, CancellationToken ct)
    {
        var p = await access.RequireAsync(q.ProjectId, ProjectRole.Read, ct);
        if (await db.BindingGetAsync(p.WorkspaceId, ct) is not { } b) return new(null, "", "", "", null);
        var login = user.UserId is { } userId ? (await db.GetUserTokenAsync(p.WorkspaceId, userId, ct))?.Login : null;
        return new(b.Id, b.Name, b.Kind, login ?? "", b.UpdatedAt);
    }
}
