using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Identity.Users;

[Access(AccessKind.Authenticated)]
public sealed record GetMyIntegrationsAdminQuery : IQuery<bool>;

public sealed class GetMyIntegrationsAdminQueryHandler(IReadSession db, ICurrentUser user) : IQueryHandler<GetMyIntegrationsAdminQuery, bool>
{
    public async ValueTask<bool> Handle(GetMyIntegrationsAdminQuery q, CancellationToken ct) =>
        user.KeyWorkspaceId is null && await db.MeIntegrationsAdminAsync(user.RequireUser(), ct);
}
