using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Login;
using Copilot.Modules.Tasks.GitHub.Persistence;

namespace Copilot.Modules.Tasks.GitHub.Settings;

public sealed class GitHubAccess(WorkspaceSettingsStore settings, GitHubAppAuth auth, UserTokens users)
{
    public Task<WorkspaceGitHubSettings> SettingsAsync(IReadSession db, Guid workspaceId, CancellationToken ct) => settings.GetAsync(db, workspaceId, ct);

    public async Task<string> RepoTokenAsync(IReadSession db, Guid workspaceId, RepoRow repo, CancellationToken ct)
    {
        if (await settings.GetAsync(db, workspaceId, ct) is { UsesToken: true } s) return s.Token!;
        if (repo.InstallationId is not { } installation)
            throw new PreconditionException("TASKS_GITHUB_REPO_NO_INSTALLATION",
                $"{repo.Owner}/{repo.Name} was bound in token mode and has no App installation: bind it again with an installation or switch to token mode");
        return await auth.InstallationTokenAsync(db, workspaceId, installation, ct);
    }

    public async Task<(string Token, string Login)> ActorTokenAsync(IReadSession db, Guid workspaceId, Guid userId, CancellationToken ct) =>
        await settings.GetAsync(db, workspaceId, ct) is { UsesToken: true } s ? (s.Token!, s.TokenLogin!) : await users.RequireAsync(db, workspaceId, userId, ct);
}
