using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Profile;

/// <summary>The caller's active sign-in sessions (devices); Current marks the one making this call.</summary>
[Access(AccessKind.Authenticated)]
public sealed record ListMySessionsQuery : IQuery<MySessions>;

/// <summary>Handles <see cref="ListMySessionsQuery"/>.</summary>
public sealed class ListMySessionsQueryHandler(IReadSession db, ICurrentUser user, IClock clock) : IQueryHandler<ListMySessionsQuery, MySessions>
{
    public async ValueTask<MySessions> Handle(ListMySessionsQuery q, CancellationToken ct) =>
        new(await db.ListUserSessionsAsync(user.RequireUser(), clock.UtcNow, ct), user.SessionId);
}
