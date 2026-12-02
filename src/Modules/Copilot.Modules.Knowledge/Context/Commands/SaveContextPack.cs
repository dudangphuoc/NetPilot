using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;
using Npgsql;

namespace Copilot.Modules.Knowledge.Context.Commands;

[Access(AccessKind.Authenticated)]
public sealed record SaveContextPackCommand(Guid? Id, string Layer, Guid? WorkspaceId, string Name, string Title, string Description, bool AutoInject,
    string McpServer) : ICommand<ContextPackView>;

public sealed class SaveContextPackCommandHandler(IWriteSession db, ICurrentUser user, WorkspaceAuthorizer auth, IClock clock)
    : ICommandHandler<SaveContextPackCommand, ContextPackView>
{
    public async ValueTask<ContextPackView> Handle(SaveContextPackCommand c, CancellationToken ct)
    {
        ContextRules.RequirePack(c.Name, c.Title, c.Description, c.McpServer);
        var id = c.Id is { } existing ? await UpdateAsync(c, existing, ct) : await CreateAsync(c, ct);
        var pack = await db.ContextGetPackAsync(id, ct) ?? throw ContextRules.NotFound();
        return new(pack, true);
    }

    private async Task<Guid> CreateAsync(SaveContextPackCommand c, CancellationToken ct)
    {
        ContextRules.RequireLayer(c.Layer);
        var shared = c.Layer == ContextLayers.Shared;
        Guid? workspace = shared ? null : c.WorkspaceId ?? throw ContextRules.Invalid("workspace_id", "Required for workspace and personal packs");
        Guid? owner = c.Layer == ContextLayers.Personal ? user.RequireUser() : null;
        if (shared && c.WorkspaceId is not null) throw ContextRules.Invalid("workspace_id", "Shared packs belong to no workspace");
        await ContextAccess.RequireCreateAsync(user, auth, c.Layer, workspace, owner, ct);
        await db.ContextLockPackScopeAsync(c.Layer, workspace, owner, ct);
        if (await db.ContextCountPacksAsync(c.Layer, workspace, owner, ct) >= ContextRules.MaxPacks)
            throw ContextRules.Limit($"at most {ContextRules.MaxPacks} {c.Layer} packs here");
        var id = Ids.New();
        if (await db.ContextPackNameTakenAsync(c.Layer, workspace, owner, c.Name, id, ct)) throw ContextRules.NameTaken();
        await UniqueAsync(() => db.ContextInsertPackAsync(id, c.Layer, workspace, owner, c.Name, c.Title, c.Description, c.AutoInject, c.McpServer,
            user.RequireUser(), clock.UtcNow, ct));
        return id;
    }

    private async Task<Guid> UpdateAsync(SaveContextPackCommand c, Guid id, CancellationToken ct)
    {
        var pack = await ContextAccess.WritableAsync(db, user, auth, id, ct);
        if (c.Layer.Length > 0 && c.Layer != pack.Layer) throw ContextRules.Invalid("layer", "The layer of a pack never changes");
        if (c.WorkspaceId is not null && c.WorkspaceId != pack.WorkspaceId) throw ContextRules.Invalid("workspace_id", "The workspace of a pack never changes");
        await db.ContextLockPackScopeAsync(pack.Layer, pack.WorkspaceId, pack.OwnerUserId, ct);
        if (await db.ContextPackNameTakenAsync(pack.Layer, pack.WorkspaceId, pack.OwnerUserId, c.Name, id, ct)) throw ContextRules.NameTaken();
        var updated = 0;
        await UniqueAsync(async () => updated = await db.ContextUpdatePackAsync(id, pack.WorkspaceId, c.Name, c.Title, c.Description, c.AutoInject, c.McpServer,
            clock.UtcNow, ct));
        return updated == 0 ? throw ContextRules.NotFound() : id;
    }

    private static async Task UniqueAsync(Func<Task> write)
    {
        try { await write(); }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation) { throw ContextRules.NameTaken(); }
    }
}
