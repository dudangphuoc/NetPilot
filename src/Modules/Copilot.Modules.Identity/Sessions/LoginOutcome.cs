namespace Copilot.Modules.Identity.Sessions;

public sealed record LoginOutcome(bool Ok, string? Token, DateTimeOffset? ExpiresAt, Guid? UserId, string? FailureReason)
{
    public static LoginOutcome Failed(string reason) => new(false, null, null, null, reason);
}
