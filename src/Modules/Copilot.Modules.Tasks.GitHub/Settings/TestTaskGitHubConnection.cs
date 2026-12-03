using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Persistence;

namespace Copilot.Modules.Tasks.GitHub.Settings;

[RequiresPermission("tasks.admin")]
public sealed record TestTaskGitHubConnectionQuery(Guid WorkspaceId) : IQuery<TaskGitHubConnectionTest>;

public sealed class TestTaskGitHubConnectionQueryHandler(IReadSession db, WorkspaceSettingsStore settings, GitHubClient client, GitHubAppAuth auth, ProjectAccess access)
    : IQueryHandler<TestTaskGitHubConnectionQuery, TaskGitHubConnectionTest>
{
    public async ValueTask<TaskGitHubConnectionTest> Handle(TestTaskGitHubConnectionQuery q, CancellationToken ct)
    {
        await access.RequireWorkspaceAsync(q.WorkspaceId, ProjectRole.Admin, ct);
        var s = await settings.GetAsync(db, q.WorkspaceId, ct);
        List<string> problems = [];
        var account = "";
        try
        {
            if (s.UsesToken)
            {
                account = await GitHubCall.RunAsync(() => client.UserLoginAsync(s.Token!, ct));
                foreach (var repo in await db.ListReposAsync(q.WorkspaceId, ct)) problems.AddRange(await RepoProblemsAsync(s.Token!, repo, ct));
            }
            else account = await auth.AppNameAsync(db, q.WorkspaceId, ct);
        }
        catch (AppException e) { problems.Add($"{e.Reason}: {e.Message}"); }
        return new(problems.Count == 0, s.Mode, account, problems);
    }

    private async Task<List<string>> RepoProblemsAsync(string token, RepoRow repo, CancellationToken ct)
    {
        try
        {
            var info = await GitHubCall.RunAsync(() => client.RepoAsync(token, repo.Owner, repo.Name, ct));
            return info.CanPush == false ? [$"{repo.Owner}/{repo.Name}: the token can read but not write (merge and review need Pull requests and Contents: write)"] : [];
        }
        catch (AppException e) { return [$"{repo.Owner}/{repo.Name}: {e.Reason}: {e.Message}"]; }
    }
}
