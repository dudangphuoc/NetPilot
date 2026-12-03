using Copilot.Data;

namespace Copilot.Modules.Tasks.Live;

public static partial class TaskEventSql
{
    [SqlQuery("Tasks/NotifyTaskEvent.sql")]
    public static partial Task NotifyTaskEventAsync(this IWriteSession db, string payload, CancellationToken ct);
}
