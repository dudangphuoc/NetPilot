using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Invites;

[Access(AccessKind.Anonymous)]
public sealed record GetInviteQuery(string Code) : IQuery<InviteInfoRow>;

public sealed class GetInviteQueryHandler(IReadSession db, IClock clock) : IQueryHandler<GetInviteQuery, InviteInfoRow>
{
    public async ValueTask<InviteInfoRow> Handle(GetInviteQuery q, CancellationToken ct) => await Invite.RequireAsync(db, q.Code, clock, ct);
}
