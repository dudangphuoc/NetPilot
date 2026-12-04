using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Authenticated)]
public sealed record AcceptProjectInviteCommand(string Token) : ICommand<InviteAccepted>;

public sealed class AcceptProjectInviteCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectMembers members)
    : ICommandHandler<AcceptProjectInviteCommand, InviteAccepted>
{
    public async ValueTask<InviteAccepted> Handle(AcceptProjectInviteCommand c, CancellationToken ct) =>
        await ProjectInvites.AcceptAsync(db, clock, members, c.Token ?? "", user.RequireUser(), ct);
}
