using Copilot.Data;
using Copilot.Modules.Tasks.GitHub.Api;
using Copilot.Modules.Tasks.GitHub.Global;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Scenarios;

public static class GitHubConnect
{
    public static SaveGlobalGitHubConnectionCommand App(RunsFixture f, string webhookSecret, string? clientSecret = null, string appId = FakeGitHub.AppId,
        string? pem = null) =>
        new(null, "App", "app", appId, FakeGitHub.ClientId, pem ?? f.GitHub.AppKey.ExportRSAPrivateKeyPem(), clientSecret ?? "", "", webhookSecret);

    public static SaveGlobalGitHubConnectionCommand Token(string token, string webhookSecret) => new(null, "Token", "token", "", "", "", "", token, webhookSecret);

    public static async Task<Guid> SaveGlobalAsync(RunsFixture f, Guid workspace, SaveGlobalGitHubConnectionCommand c)
    {
        var bound = await f.InScope(f.Gina, sp => sp.GetRequiredService<IReadSession>().BindingGetAsync(workspace, CancellationToken.None));
        return await f.As(f.Gina, m => m.Send(c with { Id = bound?.Id, Name = $"{c.Name} {workspace.ToString("N")[^8..]}" }).AsTask(), instanceAdmin: true);
    }

    public static async Task<Guid> BindAsync(RunsFixture f, Guid workspace, SaveGlobalGitHubConnectionCommand c)
    {
        var id = await SaveGlobalAsync(f, workspace, c);
        await f.InScope(f.Gina, async sp =>
        {
            await sp.GetRequiredService<IWriteSession>().BindingSetAsync(workspace, id, f.Gina, sp.GetRequiredService<IClock>().UtcNow, CancellationToken.None);
            return true;
        });
        f.Get<GitHubAppAuth>().Forget(workspace);
        return id;
    }

    public static async Task<Guid> BindProjectAsync(RunsFixture f, Guid projectAdmin, Guid projectId, Guid workspace, SaveGlobalGitHubConnectionCommand c)
    {
        var id = await SaveGlobalAsync(f, workspace, c);
        await f.As(projectAdmin, m => m.Send(new SetProjectGitHubCommand(projectId, id)).AsTask());
        return id;
    }

    public static async Task<GitHubGlobalView> ViewAsync(RunsFixture f, Guid user, Guid id, bool instanceAdmin = false) =>
        (await f.As(user, m => m.Query(new ListGlobalGitHubConnectionsQuery()).AsTask(), instanceAdmin)).Single(g => g.Id == id);

    public static async Task CleanupAsync(RunsFixture f, Guid member, Guid projectId, Guid workspace)
    {
        var global = (await f.As(member, m => m.Query(new GetProjectGitHubQuery(projectId)).AsTask())).GlobalConnectionId;
        await IntegrationsCleanup.GitHubAsync(f.Connection, [workspace], global is { } g ? [g] : []);
    }
}
