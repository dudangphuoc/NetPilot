using Copilot.Data;
using Copilot.Modules.Identity.Sessions;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Access;

public sealed class ProjectInviteSignup(IWriteSession db, IClock clock, ProjectMembers members) : IProjectInviteSignup
{
    public async Task<Guid> RedeemAsync(string token, Guid userId, string email, CancellationToken ct) =>
        (await ProjectInvites.AcceptAsync(db, clock, members, token, userId, ct)).WorkspaceId;
}
