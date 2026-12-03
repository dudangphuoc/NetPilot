using Copilot.Data;

namespace Copilot.Modules.Tasks.Jira.Global;

public static partial class JiraDuplicateSql
{
    [SqlQuery("Tasks_Jira/DuplicateConnection.sql")]
    public static partial Task DuplicateConnectionAsync(this IWriteSession db, Guid id, Guid sourceWorkspaceId, Guid targetWorkspaceId, Guid? createdBy,
        DateTimeOffset now, CancellationToken ct);
}
