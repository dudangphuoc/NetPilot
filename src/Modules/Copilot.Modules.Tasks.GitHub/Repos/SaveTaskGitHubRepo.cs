using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Login;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Modules.Tasks.GitHub.Settings;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Repos;

[RequiresPermission("tasks.admin")]
public sealed record SaveTaskGitHubRepoCommand(Guid WorkspaceId, long InstallationId, string Owner, string Name) : ICommand<RepoRow>;

public sealed class SaveTaskGitHubRepoCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, UserTokens tokens,
    GitHubClient client, GitHubAppAuth auth, WorkspaceSettingsStore settings, ProjectAccess access) : ICommandHandler<SaveTaskGitHubRepoCommand, RepoRow>
{
    public async ValueTask<RepoRow> Handle(SaveTaskGitHubRepoCommand c, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(c.WorkspaceId, ProjectRole.Admin, ct);
        var (owner, name) = (c.Owner.Trim(), c.Name.Trim());
        var mode = await settings.GetAsync(db, c.WorkspaceId, ct);
        if ((!mode.UsesToken && c.InstallationId <= 0) || owner.Length is 0 or > 100 || name.Length is 0 or > 100)
            throw new ValidationException(new Dictionary<string, string> { ["repo"] = "installation_id > 0 (App mode), owner and name 1 to 100 characters" });
        var (repo, installation) = mode.UsesToken ? (await TokenRepoAsync(mode.Token!, owner, name, ct), (long?)null)
            : (await AppRepoAsync(c, owner, name, ct), c.InstallationId);
        var id = await db.UpsertRepoAsync(Ids.New(), c.WorkspaceId, installation, repo.Owner, repo.Name, repo.AllowedMethods, clock.UtcNow, ct);
        return await db.GetRepoAsync(c.WorkspaceId, id, ct) ?? throw new NotFoundException("TASKS_GITHUB_REPO_NOT_FOUND", "No such repo");
    }

    private async Task<GitHubRepoInfo> TokenRepoAsync(string token, string owner, string name, CancellationToken ct)
    {
        try { return await GitHubCall.RunAsync(() => client.RepoAsync(token, owner, name, ct)); }
        catch (AppException e) when (e is NotFoundException or PreconditionException { Reason: "TASKS_GITHUB_ACCESS" })
        {
            throw new ForbiddenException("TASKS_GITHUB_TOKEN_CANNOT_READ_REPO",
                $"The workspace token cannot read {owner}/{name}: grant the token access to this repository on GitHub");
        }
    }

    private async Task<GitHubRepoInfo> AppRepoAsync(SaveTaskGitHubRepoCommand c, string owner, string name, CancellationToken ct)
    {
        var userId = user.RequireUser();
        var (userToken, _) = await tokens.RequireAsync(db, c.WorkspaceId, userId, ct);
        var installation = (await GitHubCall.RunAsync(() => client.UserInstallationsAsync(userToken, ct))).FirstOrDefault(i => i.Id == c.InstallationId)
            ?? throw new ForbiddenException("TASKS_GITHUB_INSTALLATION_NOT_YOURS",
                $"Your GitHub account cannot see installation {c.InstallationId} of the App: install the App on the organisation or ask its owner");
        if (await auth.RepoInstallationAsync(db, c.WorkspaceId, owner, name, ct) != c.InstallationId)
            throw new ForbiddenException("TASKS_GITHUB_REPO_NOT_IN_INSTALLATION",
                $"{owner}/{name} is not one of the repositories granted to installation {c.InstallationId}: add it to the App installation on GitHub");
        var token = await auth.InstallationTokenAsync(db, c.WorkspaceId, c.InstallationId, ct);
        var repo = await GitHubCall.RunAsync(() => client.RepoAsync(token, owner, name, ct));
        await db.UpsertInstallationAsync(c.WorkspaceId, c.InstallationId, installation.Account.Length > 0 ? installation.Account : repo.Owner, userId,
            clock.UtcNow, ct);
        return repo;
    }
}
