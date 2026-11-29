using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Knowledge.Commands;

[RequiresPermission("knowledge.manage")]
public sealed record ReprocessSourceCommand(Guid WorkspaceId, Guid SourceId) : ICommand<bool>;

public sealed class ReprocessSourceCommandHandler(IWriteSession db, IClock clock) : ICommandHandler<ReprocessSourceCommand, bool>
{
    public async ValueTask<bool> Handle(ReprocessSourceCommand c, CancellationToken ct) =>
        await db.RequeueSourceAsync(c.WorkspaceId, c.SourceId, clock.UtcNow, ct) == 1 ? true
            : throw new ConflictException("KNOWLEDGE_SOURCE_BUSY", "The source does not exist or is being processed");
}
