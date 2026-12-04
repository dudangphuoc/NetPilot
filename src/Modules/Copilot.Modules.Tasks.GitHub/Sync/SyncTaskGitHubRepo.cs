using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.GitHub.Sync;

[Access(AccessKind.Internal)]
public sealed record SyncTaskGitHubRepoCommand(Guid WorkspaceId, Guid RepoId, Guid Lease, DateTimeOffset StartedAt) : ICommand<int>;

public sealed class SyncTaskGitHubRepoCommandHandler(IWriteSession db, IClock clock, RepoSync sync, GitHubAppOptions options)
    : ICommandHandler<SyncTaskGitHubRepoCommand, int>
{
    public async ValueTask<int> Handle(SyncTaskGitHubRepoCommand c, CancellationToken ct)
    {
        var count = await sync.SyncAsync(c.WorkspaceId, c.RepoId, ct);
        var now = clock.UtcNow;
        await db.InsertSyncRunAsync(Ids.New(), c.WorkspaceId, c.RepoId, "succeeded", count, null, c.StartedAt, now, ct);
        await db.TrimSyncRunsAsync(c.WorkspaceId, c.RepoId, ct);
        await db.ReleaseRepoSyncAsync(c.WorkspaceId, c.RepoId, c.Lease, now, options.PollMinutes, ct);
        return count;
    }
}
