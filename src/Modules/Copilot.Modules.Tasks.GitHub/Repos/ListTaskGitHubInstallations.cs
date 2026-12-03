using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Login;
using Copilot.Modules.Tasks.GitHub.Settings;

namespace Copilot.Modules.Tasks.GitHub.Repos;

[RequiresPermission("tasks.admin")]
public sealed record ListTaskGitHubInstallationsQuery(Guid WorkspaceId) : IQuery<List<GitHubInstallation>>;

public sealed class ListTaskGitHubInstallationsQueryHandler(IReadSession db, ICurrentUser user, UserTokens tokens, GitHubClient client,
    WorkspaceSettingsStore settings, ProjectAccess access)
    : IQueryHandler<ListTaskGitHubInstallationsQuery, List<GitHubInstallation>>
{
    public async ValueTask<List<GitHubInstallation>> Handle(ListTaskGitHubInstallationsQuery q, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(q.WorkspaceId, ProjectRole.Admin, ct);
        if ((await settings.GetAsync(db, q.WorkspaceId, ct)).UsesToken)
            throw new PreconditionException("TASKS_GITHUB_TOKEN_MODE", "This workspace reaches GitHub with a token: installations apply to App mode only");
        var (token, _) = await tokens.RequireAsync(db, q.WorkspaceId, user.RequireUser(), ct);
        return await GitHubCall.RunAsync(() => client.UserInstallationsAsync(token, ct));
    }
}
