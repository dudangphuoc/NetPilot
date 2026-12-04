using Copilot.Data;

namespace Copilot.Modules.Tasks.Sync;

public interface IProjectSyncSource
{
    string Source { get; }

    Task<bool?> RequestAsync(IWriteSession db, Guid workspaceId, DateTimeOffset now, CancellationToken ct);

    Task<ProjectSyncState?> StateAsync(IReadSession db, Guid workspaceId, DateTimeOffset now, CancellationToken ct);
}
