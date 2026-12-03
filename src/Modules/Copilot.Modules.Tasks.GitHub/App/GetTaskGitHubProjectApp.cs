using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.GitHub.Persistence;

namespace Copilot.Modules.Tasks.GitHub.App;

[RequiresPermission("tasks.admin")]
public sealed record GetTaskGitHubProjectAppQuery(Guid WorkspaceId) : IQuery<TaskGitHubProjectApp>;

public sealed class GetTaskGitHubProjectAppQueryHandler(IReadSession db, ICurrentUser user, ProjectAccess access, AppSecretStore secrets)
    : IQueryHandler<GetTaskGitHubProjectAppQuery, TaskGitHubProjectApp>
{
    public async ValueTask<TaskGitHubProjectApp> Handle(GetTaskGitHubProjectAppQuery q, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(q.WorkspaceId, ProjectRole.Admin, ct);
        var token = user.UserId is { } userId ? await db.GetUserTokenAsync(q.WorkspaceId, userId, ct) : null;
        return TaskGitHubProjectApp.Of(q.WorkspaceId, await secrets.FindAsync(db, q.WorkspaceId, ct), token?.Login);
    }
}
