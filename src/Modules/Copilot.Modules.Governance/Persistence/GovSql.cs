using Copilot.Data;

namespace Copilot.Modules.Governance.Persistence;

/// <summary>Typed SQL for policies, kill switches and audit (Sql/Gov).</summary>
public static partial class GovSql
{
    [SqlQuery("Gov/MaxPolicyVersion.sql")]
    public static partial Task<int> MaxPolicyVersionAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Gov/InsertPolicy.sql")]
    public static partial Task InsertPolicyAsync(this IWriteSession db, Guid id, Guid workspaceId, int version, string yaml, Guid? createdBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Gov/PolicyAt.sql")]
    public static partial Task<PolicyRow?> PolicyAtAsync(this IReadSession db, Guid workspaceId, int version, CancellationToken ct);

    [SqlQuery("Gov/LatestPolicy.sql")]
    public static partial Task<PolicyRow?> LatestPolicyAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Gov/KillState.sql")]
    public static partial Task<KillStateRow?> KillStateAsync(this IReadSession db, Guid? workspaceId, CancellationToken ct);

    [SqlQuery("Gov/UpsertKillSwitch.sql")]
    public static partial Task UpsertKillSwitchAsync(this IWriteSession db, Guid id, Guid? workspaceId, bool active, string reason, Guid? setBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Gov/InsertAudit.sql")]
    public static partial Task InsertAuditAsync(this IWriteSession db, Guid id, DateTimeOffset at, Guid? workspaceId, Guid? actor, string action, string target, string detail, CancellationToken ct);

    [SqlQuery("Gov/ListAudit.sql")]
    public static partial Task<List<AuditRow>> ListAuditAsync(this IReadSession db, Guid workspaceId, int limit, CancellationToken ct);
}
