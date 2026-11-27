namespace Copilot.Modules.Identity.Sessions;

/// <summary>VerificationRequired: a verification mail went out and sign-in waits for the link (C-46).</summary>
public sealed record RegisterResult(Guid UserId, Guid WorkspaceId, bool VerificationRequired);
