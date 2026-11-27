using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Invites;

/// <summary>What an invite code opens, before sign-in (the sign-up form names the workspace); unusable → not
/// found.</summary>
[Access(AccessKind.Anonymous)]
public sealed record GetInviteQuery(string Code) : IQuery<InviteInfoRow>;

/// <summary>Handles <see cref="GetInviteQuery"/>.</summary>
public sealed class GetInviteQueryHandler(IReadSession db, IClock clock) : IQueryHandler<GetInviteQuery, InviteInfoRow>
{
    public async ValueTask<InviteInfoRow> Handle(GetInviteQuery q, CancellationToken ct) => await Invite.RequireAsync(db, q.Code, clock, ct);
}
