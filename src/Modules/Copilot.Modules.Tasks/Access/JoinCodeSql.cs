using Copilot.Data;

namespace Copilot.Modules.Tasks.Access;

public static partial class JoinCodeSql
{
    [SqlQuery("Tasks/ProjectJoinCodeGet.sql")]
    public static partial Task<string?> ProjectJoinCodeGetAsync(this IReadSession db, Guid projectId, CancellationToken ct);
}
