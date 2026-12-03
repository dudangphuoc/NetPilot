using Copilot.Data;

namespace Copilot.Modules.Tasks.Extensibility;

public static partial class IntegrationsAdminSql
{
    [SqlQuery("Iam/UserIsIntegrationsAdmin.sql")]
    public static partial Task<bool> UserIsIntegrationsAdminAsync(this IReadSession db, Guid userId, CancellationToken ct);
}
