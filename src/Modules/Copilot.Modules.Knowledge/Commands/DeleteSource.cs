using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Modules.Knowledge.Stores;
using Copilot.Security;

namespace Copilot.Modules.Knowledge.Commands;

[RequiresPermission("workspace.read")]
public sealed record DeleteSourceCommand(Guid WorkspaceId, Guid SourceId) : ICommand<bool>;

public sealed class DeleteSourceCommandHandler(IWriteSession db, IClock clock, IVectorIndex vectors, IGraphIndex graph, ChunkPackStore packs, ICurrentUser user,
    WorkspaceAuthorizer auth)
    : ICommandHandler<DeleteSourceCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteSourceCommand c, CancellationToken ct)
    {
        var source = await db.GetSourceAsync(c.WorkspaceId, c.SourceId, ct) ?? throw new NotFoundException("KNOWLEDGE_SOURCE_NOT_FOUND", "No such source");
        if (source.OwnerUserId is null || source.OwnerUserId != user.UserId) await auth.RequireAsync(c.WorkspaceId, "knowledge.manage", ct);
        if (await db.DeleteSourceAsync(c.WorkspaceId, c.SourceId, clock.UtcNow, ct) == 0) throw new NotFoundException("KNOWLEDGE_SOURCE_NOT_FOUND", "No such source");
        await vectors.DeleteSourceAsync(c.WorkspaceId, c.SourceId, ct);
        await graph.DeleteSourceAsync(c.WorkspaceId, c.SourceId, ct);
        await packs.DeleteAsync(c.WorkspaceId, c.SourceId, ct);
        return true;
    }
}
