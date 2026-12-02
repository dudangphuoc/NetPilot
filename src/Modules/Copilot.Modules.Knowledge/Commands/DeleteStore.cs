using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Modules.Knowledge.Stores;
using Copilot.Security;

namespace Copilot.Modules.Knowledge.Commands;

[Access(AccessKind.Authenticated, "workspace.manage")]
public sealed record DeleteStoreCommand(Guid? WorkspaceId, Guid StoreId) : ICommand<bool>;

public sealed class DeleteStoreCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, WorkspaceAuthorizer auth, VectorStoreRegistry registry,
    IAfterCommit afterCommit) : ICommandHandler<DeleteStoreCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteStoreCommand c, CancellationToken ct)
    {
        var workspace = StoreAccess.Workspace(c.WorkspaceId);
        await StoreAccess.RequireAsync(user, auth, workspace, "workspace.manage", ct);
        var row = await db.GetStoreConfigAsync(c.StoreId, ct);
        if (row is null || row.WorkspaceId != workspace) throw new NotFoundException("KNOWLEDGE_STORE_NOT_FOUND", "No such vector store");
        if (row.Kind == StoreKinds.Builtin) throw new PreconditionException("KNOWLEDGE_STORE_BUILTIN", "The built-in store cannot be deleted");
        if (await db.StoreInUseAsync(c.StoreId, ct) || await db.DeleteStoreAsync(c.StoreId, workspace, clock.UtcNow, ct) == 0)
            throw new ConflictException("KNOWLEDGE_STORE_IN_USE", "The store is the default or a workspace uses it (or is moving to it)");
        afterCommit.Enqueue("knowledge-store:" + c.StoreId, _ => { registry.Remove(c.StoreId); return Task.CompletedTask; });
        return true;
    }
}
