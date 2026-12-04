using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Projects;

[Access(AccessKind.Authenticated)]
public sealed record DeleteTaskProjectCommand(Guid ProjectId) : ICommand<bool>;

public sealed class DeleteTaskProjectCommandHandler(IWriteSession db, IClock clock, ProjectAccess access) : ICommandHandler<DeleteTaskProjectCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteTaskProjectCommand c, CancellationToken ct)
    {
        var p = await access.RequireAsync(c.ProjectId, ProjectRole.Owner, ct);
        await db.ProjectUnpublishAsync(p.Id, ct);
        await db.ProjectDeleteMembersAsync(p.Id, ct);
        await db.ProjectDeleteWorkspaceAsync(p.WorkspaceId, clock.UtcNow, ct);
        return true;
    }
}
