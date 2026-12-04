using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;

namespace Copilot.Modules.Tasks.GitHub.Global;

[Access(AccessKind.Authenticated)]
public sealed record ListGlobalGitHubConnectionsQuery : IQuery<List<GitHubGlobalView>>;

public sealed class ListGlobalGitHubConnectionsQueryHandler(IReadSession db, IntegrationsAdmin admin)
    : IQueryHandler<ListGlobalGitHubConnectionsQuery, List<GitHubGlobalView>>
{
    public async ValueTask<List<GitHubGlobalView>> Handle(ListGlobalGitHubConnectionsQuery q, CancellationToken ct)
    {
        var full = await admin.IsAsync(ct);
        return [.. (await db.GlobalListAsync(ct)).Select(g => full
            ? new GitHubGlobalView(g.Id, g.Name, g.Kind, g.AppId, g.ClientId, g.TokenLogin, g.ClientSecretSaved, g.UpdatedAt, g.Projects,
                g.WebhookSecretSaved, g.PollMinutes, g.LastSyncedAt, g.NextSyncAt)
            : new GitHubGlobalView(g.Id, g.Name, g.Kind, "", "", "", false, g.UpdatedAt, 0, false, g.PollMinutes, g.LastSyncedAt, g.NextSyncAt))];
    }
}
