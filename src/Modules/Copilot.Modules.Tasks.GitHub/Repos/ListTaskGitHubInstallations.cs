using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Login;
using Copilot.Modules.Tasks.GitHub.Settings;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.GitHub.Repos;

[RequiresPermission("tasks.admin")]
public sealed record ListTaskGitHubInstallationsQuery(Guid WorkspaceId) : IQuery<List<GitHubInstallation>>;

public sealed class ListTaskGitHubInstallationsQueryHandler(IReadSession db, ICurrentUser user, TaskPolicies policies, UserTokens tokens, GitHubClient client,
    WorkspaceSettingsStore settings)
    : IQueryHandler<ListTaskGitHubInstallationsQuery, List<GitHubInstallation>>
{
    public async ValueTask<List<GitHubInstallation>> Handle(ListTaskGitHubInstallationsQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.GitHub, ct);
        if ((await settings.GetAsync(db, q.WorkspaceId, ct)).UsesToken)
            throw new PreconditionException("TASKS_GITHUB_TOKEN_MODE", "This workspace reaches GitHub with a token: installations apply to App mode only");
        var (token, _) = await tokens.RequireAsync(db, user.RequireUser(), ct);
        return await GitHubCall.RunAsync(() => client.UserInstallationsAsync(token, ct));
    }
}
