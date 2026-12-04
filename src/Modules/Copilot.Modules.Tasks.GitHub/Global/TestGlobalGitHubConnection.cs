using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Global;

[Access(AccessKind.Authenticated)]
public sealed record TestGlobalGitHubConnectionQuery(Guid Id) : IQuery<GitHubGlobalTest>;

public sealed class TestGlobalGitHubConnectionQueryHandler(IReadSession db, IntegrationsAdmin admin, SecretBox box, GitHubClient client, IClock clock)
    : IQueryHandler<TestGlobalGitHubConnectionQuery, GitHubGlobalTest>
{
    public async ValueTask<GitHubGlobalTest> Handle(TestGlobalGitHubConnectionQuery q, CancellationToken ct)
    {
        await admin.RequireAsync(ct);
        var g = await db.GlobalGetAsync(q.Id, ct) ?? throw SaveGlobalGitHubConnectionCommandHandler.NotFound();
        var owner = GlobalIntegrations.OwnerId;
        List<string> problems = [];
        var account = "";
        try
        {
            if (g.Kind == SaveGlobalGitHubConnectionCommandHandler.Token)
            {
                var token = box.Open(g.Token!, g.KeyVersion, owner);
                account = await GitHubCall.RunAsync(() => client.UserLoginAsync(token, ct));
                foreach (var repo in await db.GlobalBoundReposAsync(g.Id, ct)) problems.AddRange(await RepoProblemsAsync(token, repo, ct));
            }
            else account = await GitHubCall.RunAsync(() => client.AppNameAsync(GitHubJwt.Create(g.AppId!, box.Open(g.PrivateKey!, g.KeyVersion, owner), clock.UtcNow), ct));
        }
        catch (AppException e) { problems.Add($"{e.Reason}: {e.Message}"); }
        return new(problems.Count == 0, g.Kind, account, problems);
    }

    private async Task<List<string>> RepoProblemsAsync(string token, GitHubRepoNameRow repo, CancellationToken ct)
    {
        try
        {
            var info = await GitHubCall.RunAsync(() => client.RepoAsync(token, repo.Owner, repo.Name, ct));
            return info.CanPush == false ? [$"{repo.Owner}/{repo.Name}: the token can read but not write (merge and review need Pull requests and Contents: write)"] : [];
        }
        catch (AppException e) { return [$"{repo.Owner}/{repo.Name}: {e.Reason}: {e.Message}"]; }
    }
}
