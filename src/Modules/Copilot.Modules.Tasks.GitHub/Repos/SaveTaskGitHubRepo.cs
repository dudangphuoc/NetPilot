using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Login;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.Policies;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Repos;

[RequiresPermission("tasks.admin")]
public sealed record SaveTaskGitHubRepoCommand(Guid WorkspaceId, long InstallationId, string Owner, string Name) : ICommand<RepoRow>;

public sealed class SaveTaskGitHubRepoCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, TaskPolicies policies, UserTokens tokens,
    GitHubClient client, GitHubAppAuth auth) : ICommandHandler<SaveTaskGitHubRepoCommand, RepoRow>
{
    public async ValueTask<RepoRow> Handle(SaveTaskGitHubRepoCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.GitHub, ct);
        var (owner, name) = (c.Owner.Trim(), c.Name.Trim());
        if (c.InstallationId <= 0 || owner.Length is 0 or > 100 || name.Length is 0 or > 100)
            throw new ValidationException(new Dictionary<string, string> { ["repo"] = "installation_id > 0, owner and name 1 to 100 characters" });
        var userId = user.RequireUser();
        var (userToken, _) = await tokens.RequireAsync(db, userId, ct);
        var installation = (await GitHubCall.RunAsync(() => client.UserInstallationsAsync(userToken, ct))).FirstOrDefault(i => i.Id == c.InstallationId)
            ?? throw new ForbiddenException("TASKS_GITHUB_INSTALLATION_NOT_YOURS",
                $"Your GitHub account cannot see installation {c.InstallationId} of the App: install the App on the organisation or ask its owner");
        var token = await auth.InstallationTokenAsync(db, c.InstallationId, ct);
        if (!await GitHubCall.RunAsync(() => client.InstallationHasRepoAsync(token, owner, name, ct)))
            throw new ForbiddenException("TASKS_GITHUB_REPO_NOT_IN_INSTALLATION",
                $"{owner}/{name} is not one of the repositories granted to installation {c.InstallationId}: add it to the App installation on GitHub");
        var repo = await GitHubCall.RunAsync(() => client.RepoAsync(token, owner, name, ct));
        var now = clock.UtcNow;
        await db.UpsertInstallationAsync(c.WorkspaceId, c.InstallationId, installation.Account.Length > 0 ? installation.Account : repo.Owner, userId, now, ct);
        var id = await db.UpsertRepoAsync(Ids.New(), c.WorkspaceId, c.InstallationId, repo.Owner, repo.Name, repo.AllowedMethods, now, ct);
        return await db.GetRepoAsync(c.WorkspaceId, id, ct) ?? throw new NotFoundException("TASKS_GITHUB_REPO_NOT_FOUND", "No such repo");
    }
}
