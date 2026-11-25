namespace Copilot.Modules.Identity.Sessions;

/// <summary>Result of a sign-in; failures are values (not exceptions) so the failure counter survives the
/// transaction.</summary>
public sealed record LoginOutcome(bool Ok, string? Token, DateTimeOffset? ExpiresAt, Guid? UserId, string? FailureReason)
{
    public static LoginOutcome Failed(string reason) => new(false, null, null, null, reason);
}
