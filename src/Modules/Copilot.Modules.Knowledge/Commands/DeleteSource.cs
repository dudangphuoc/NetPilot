using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Knowledge.Graph;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Knowledge.Commands;

/// <summary>Remove a source: its chunks and its graph edges (entities left without edges go too).</summary>
[RequiresPermission("agent.write")]
public sealed record DeleteSourceCommand(Guid WorkspaceId, Guid SourceId) : ICommand<bool>;

/// <summary>Handles <see cref="DeleteSourceCommand"/>.</summary>
public sealed class DeleteSourceCommandHandler(IWriteSession db, IClock clock, GraphStore graph) : ICommandHandler<DeleteSourceCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteSourceCommand c, CancellationToken ct)
    {
        if (await db.DeleteSourceAsync(c.WorkspaceId, c.SourceId, clock.UtcNow, ct) == 0) throw new NotFoundException("KNOWLEDGE_SOURCE_NOT_FOUND", "No such source");
        await db.DeleteChunksAsync(c.SourceId, ct);
        await graph.DeleteSourceAsync(c.WorkspaceId, c.SourceId, ct);
        return true;
    }
}
