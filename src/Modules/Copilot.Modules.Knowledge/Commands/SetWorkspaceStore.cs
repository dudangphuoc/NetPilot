using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Modules.Knowledge.Stores;
using Copilot.Security;

namespace Copilot.Modules.Knowledge.Commands;

[RequiresPermission("workspace.manage")]
public sealed record SetWorkspaceStoreCommand(Guid WorkspaceId, Guid StoreId) : ICommand<StoreStatusRow>;

public sealed class SetWorkspaceStoreCommandHandler(IWriteSession db, IClock clock, VectorStoreRegistry registry) : ICommandHandler<SetWorkspaceStoreCommand, StoreStatusRow>
{
    public async ValueTask<StoreStatusRow> Handle(SetWorkspaceStoreCommand c, CancellationToken ct)
    {
        var store = await db.GetStoreConfigAsync(c.StoreId, ct);
        if (store is null || (store.WorkspaceId is { } owner && owner != c.WorkspaceId)) throw new NotFoundException("KNOWLEDGE_STORE_NOT_FOUND", "No such vector store");
        if (!registry.Supports(store.Kind)) throw new PreconditionException("KNOWLEDGE_STORE_KIND", $"Vector store kind {store.Kind} is not available on this node");
        var route = await db.ResolveWorkspaceStoreAsync(c.WorkspaceId, ct) ?? new WorkspaceStoreRow(StoreKinds.BuiltinId, null, "active");
        if (route.StoreId != c.StoreId && await db.GetStoreConfigAsync(route.StoreId, ct) is { } current && await StoreLocation.SameAsync(current, store, ct))
            throw new PreconditionException("KNOWLEDGE_STORE_SAME_LOCATION", "The chosen store keeps its vectors in the same place as the current one");
        var now = clock.UtcNow;
        var changed = route.State == "migrating" ? 0
            : route.StoreId == c.StoreId ? await db.KeepWorkspaceStoreAsync(c.WorkspaceId, route.StoreId, now, ct)
            : await db.StartStoreMoveAsync(c.WorkspaceId, route.StoreId, c.StoreId, await db.CountMovableSourcesAsync(c.WorkspaceId, ct), now, ct);
        if (changed == 0) throw new ConflictException("KNOWLEDGE_STORE_BUSY", "The workspace is already moving to another store");
        return await db.WorkspaceStoreStatusAsync(c.WorkspaceId, ct) ?? throw new NotFoundException("KNOWLEDGE_STORE_NOT_FOUND", "No vector store for this workspace");
    }
}
