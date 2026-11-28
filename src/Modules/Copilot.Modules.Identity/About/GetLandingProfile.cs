using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.About;

/// <summary>Landing page, no sign-in: the main workspace's profile when it is marked to be shown there, else
/// null.</summary>
[Access(AccessKind.Anonymous)]
public sealed record GetLandingProfileQuery : IQuery<WorkspaceProfile?>;

/// <summary>Handles <see cref="GetLandingProfileQuery"/>.</summary>
public sealed class GetLandingProfileQueryHandler(IReadSession db) : IQueryHandler<GetLandingProfileQuery, WorkspaceProfile?>
{
    public async ValueTask<WorkspaceProfile?> Handle(GetLandingProfileQuery q, CancellationToken ct) =>
        await db.GetLandingProfileIdAsync(ct) is { } id ? await GetWorkspaceProfileQueryHandler.LoadAsync(db, id, ct) : null;
}
