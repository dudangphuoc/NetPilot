using Copilot.Data;

namespace Copilot.Modules.Identity.Users;

public static partial class MeSql
{
    [SqlQuery("Iam/MeIntegrationsAdmin.sql")]
    public static partial Task<bool> MeIntegrationsAdminAsync(this IReadSession db, Guid userId, CancellationToken ct);
}
