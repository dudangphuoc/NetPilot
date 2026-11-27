using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Workspaces;

/// <summary>The caller and their workspaces.</summary>
[Access(AccessKind.Authenticated)]
public sealed record GetMeQuery : IQuery<MeDto>;

/// <summary>Handles <see cref="GetMeQuery"/>.</summary>
public sealed class GetMeQueryHandler(IReadSession db, ICurrentUser user, RoleMatrix matrix) : IQueryHandler<GetMeQuery, MeDto>
{
    public async ValueTask<MeDto> Handle(GetMeQuery q, CancellationToken ct)
    {
        var id = user.RequireUser();
        var row = await db.GetUserAsync(id, ct) ?? throw new UnauthenticatedException("IAM_UNAUTHENTICATED", "User disabled");
        var workspaces = await db.ListMembershipsAsync(id, ct);
        return new MeDto(row, user.KeyWorkspaceId, user.KeyWorkspaceId is { } k ? [.. workspaces.Where(w => w.WorkspaceId == k)] : workspaces,
            await matrix.ExpandedAsync(ct));
    }
}
