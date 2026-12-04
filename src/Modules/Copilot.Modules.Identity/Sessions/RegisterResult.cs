namespace Copilot.Modules.Identity.Sessions;

public sealed record RegisterResult(Guid UserId, Guid WorkspaceId, bool VerificationRequired, bool PendingApproval = false);
