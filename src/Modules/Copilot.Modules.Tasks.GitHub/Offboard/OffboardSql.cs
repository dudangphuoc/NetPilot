using Copilot.Data;

namespace Copilot.Modules.Tasks.GitHub.Offboard;

public static partial class OffboardSql
{
    [SqlQuery("Tasks_github/OffboardDeleteUserTokens.sql")]
    public static partial Task OffboardDeleteUserTokensAsync(this IWriteSession db, Guid userId, CancellationToken ct);
}
