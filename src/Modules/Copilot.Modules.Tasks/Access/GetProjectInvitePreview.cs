using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Anonymous)]
public sealed record GetProjectInvitePreviewQuery(string Token) : IQuery<ProjectInviteRow>;

public sealed class GetProjectInvitePreviewQueryHandler(IReadSession db, IClock clock) : IQueryHandler<GetProjectInvitePreviewQuery, ProjectInviteRow>
{
    public async ValueTask<ProjectInviteRow> Handle(GetProjectInvitePreviewQuery q, CancellationToken ct) =>
        await ProjectInvites.RequireOpenAsync(db, clock, q.Token ?? "", ct);
}
