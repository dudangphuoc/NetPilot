namespace Copilot.Modules.Identity.Sessions;

public interface IProjectInviteSignup
{
    Task<Guid> RedeemAsync(string token, Guid userId, string email, CancellationToken ct);
}
