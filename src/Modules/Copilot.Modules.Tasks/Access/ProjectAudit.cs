using Copilot.Data;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Access;

public static class ProjectAudit
{
    public const string InviteCreated = "invite_created";
    public const string InviteRevoked = "invite_revoked";
    public const string InviteAccepted = "invite_accepted";
    public const string RequestCreated = "request_created";
    public const string RequestApproved = "request_approved";
    public const string RequestRejected = "request_rejected";
    public const string RequestCancelled = "request_cancelled";
    public const string RoleChanged = "role_changed";
    public const string MemberRemoved = "member_removed";
    public const string OwnerTransferred = "owner_transferred";

    public static Task WriteAsync(IWriteSession db, IClock clock, Guid projectId, Guid? actorId, Guid? targetUserId, string? targetEmail, string action,
        string? role, CancellationToken ct) =>
        db.ProjectAuditInsertAsync(Ids.New(), projectId, actorId, targetUserId, targetEmail, action, role, clock.UtcNow, ct);
}
