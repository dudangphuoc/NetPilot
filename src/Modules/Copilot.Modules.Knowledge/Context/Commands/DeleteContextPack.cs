using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Knowledge.Context.Commands;

[Access(AccessKind.Authenticated)]
public sealed record DeleteContextPackCommand(Guid Id) : ICommand<bool>;

public sealed class DeleteContextPackCommandHandler(IWriteSession db, ICurrentUser user, WorkspaceAuthorizer auth, IClock clock)
    : ICommandHandler<DeleteContextPackCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteContextPackCommand c, CancellationToken ct)
    {
        var pack = await ContextAccess.WritableAsync(db, user, auth, c.Id, ct);
        if (await db.ContextLockPackAsync(pack.Id, ct) is null) throw ContextRules.NotFound();
        if (await db.ContextPackInUseAsync(pack.Id, ct))
            throw new ConflictException("KNOWLEDGE_CONTEXT_PACK_IN_USE", "A connector still writes into this pack; delete the connector first");
        if (await db.ContextDeletePackAsync(pack.Id, pack.WorkspaceId, clock.UtcNow, ct) == 0) throw ContextRules.NotFound();
        await db.ContextDeletePackChunksAsync(pack.Id, ct);
        return true;
    }
}
