using Copilot.Data;

namespace Copilot.Modules.Tasks.Reports.Projects;

public static partial class LayoutDuplicateSql
{
    [SqlQuery("Tasks/LayoutDuplicate.sql")]
    public static partial Task LayoutDuplicateAsync(this IWriteSession db, Guid sourceProjectId, Guid targetProjectId, DateTimeOffset now, CancellationToken ct);
}
