using Copilot.Data;

namespace Copilot.Modules.Identity.Persistence;

/// <summary>Typed SQL for workspace invites (Sql/Iam).</summary>
public static partial class InviteSql
{
    [SqlQuery("Iam/InsertInvite.sql")]
    public static partial Task InsertInviteAsync(this IWriteSession db, string code, Guid workspaceId, string role, Guid createdBy, DateTimeOffset now,
        DateTimeOffset? expiresAt, int? maxUses, CancellationToken ct);

    [SqlQuery("Iam/ListInvites.sql")]
    public static partial Task<List<InviteRow>> ListInvitesAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Iam/RevokeInvite.sql")]
    public static partial Task RevokeInviteAsync(this IWriteSession db, Guid workspaceId, string code, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/GetInvite.sql")]
    public static partial Task<InviteInfoRow?> GetInviteAsync(this IReadSession db, string code, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/UseInvite.sql")]
    public static partial Task UseInviteAsync(this IWriteSession db, string code, CancellationToken ct);
}
