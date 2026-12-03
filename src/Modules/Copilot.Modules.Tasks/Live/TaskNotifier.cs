using Copilot.Data;

namespace Copilot.Modules.Tasks.Live;

public sealed class TaskNotifier
{
    public Task NotifyAsync(IWriteSession db, string workspaceId, string itemId, string kind, CancellationToken ct) =>
        db.NotifyTaskEventAsync(TaskEventJson.Write(new TaskEvent(workspaceId, itemId, kind)), ct);
}
