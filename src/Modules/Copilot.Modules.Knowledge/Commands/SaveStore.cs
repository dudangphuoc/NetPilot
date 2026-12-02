using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Modules.Knowledge.Stores;
using Copilot.Security;

namespace Copilot.Modules.Knowledge.Commands;

[Access(AccessKind.Authenticated, "workspace.manage")]
public sealed record SaveStoreCommand(Guid? WorkspaceId, Guid? Id, string Name, string Kind, string Endpoint, string Collection, string Secret, bool IsDefault)
    : ICommand<StoreRow>;

public sealed class SaveStoreCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, WorkspaceAuthorizer auth, SecretBox box, VectorStoreRegistry registry,
    StoreHostGuard guard, IAfterCommit afterCommit, DataSources sources) : ICommandHandler<SaveStoreCommand, StoreRow>
{
    public async ValueTask<StoreRow> Handle(SaveStoreCommand c, CancellationToken ct)
    {
        var workspace = StoreAccess.Workspace(c.WorkspaceId);
        await StoreAccess.RequireAsync(user, auth, workspace, "workspace.manage", ct);
        if (c.IsDefault && workspace is not null) throw new InvalidArgumentException("VALIDATION_FAILED", "is_default: only instance stores can be the default");
        var existing = c.Id is { } id ? await db.GetStoreConfigAsync(id, ct) : null;
        if (c.Id is not null && (existing is null || existing.WorkspaceId != workspace)) throw new NotFoundException("KNOWLEDGE_STORE_NOT_FOUND", "No such vector store");
        var storeId = existing?.Id ?? Ids.New();
        var kind = existing?.Kind ?? c.Kind.Trim();
        if (existing is not null && c.Kind.Trim().Length > 0 && c.Kind.Trim() != kind)
            throw new InvalidArgumentException("KNOWLEDGE_STORE_KIND", "The kind of a store cannot change; create a new store and move to it");
        var config = await ConfigAsync(kind, existing, c, workspace, ct);
        var isDefault = c.IsDefault || existing?.IsDefault == true;
        if (isDefault && existing?.IsDefault != true) await MakeDefaultAsync(storeId, ct);
        var name = StoreInput.Name(c.Name);
        var secret = c.Secret.Length > 0 ? box.Seal(c.Secret, storeId) : null;
        int? version = secret is null ? null : box.CurrentVersion;
        if (existing is null)
            await db.InsertStoreAsync(storeId, workspace, kind, name, config.Endpoint, config.Collection, secret, version, StoreInput.Hint(kind, c.Secret), isDefault,
                user.RequireUser(), clock.UtcNow, ct);
        else
            await db.UpdateStoreAsync(storeId, workspace, name, config.Endpoint, config.Collection, secret, version, StoreInput.Hint(kind, c.Secret), isDefault, clock.UtcNow, ct);
        afterCommit.Enqueue("knowledge-store:" + storeId, _ => { registry.Invalidate(storeId); return Task.CompletedTask; });
        return (await db.ListStoresAsync(workspace, ct)).Single(s => s.Id == storeId);
    }

    private async Task<StoreConfig> ConfigAsync(string kind, StoreConfigRow? existing, SaveStoreCommand c, Guid? workspace, CancellationToken ct)
    {
        if (kind == StoreKinds.Builtin)
        {
            if (existing is null) throw new InvalidArgumentException("KNOWLEDGE_STORE_KIND", "kind: pgvector | qdrant");
            if (c.Secret.Length > 0) throw new InvalidArgumentException("KNOWLEDGE_STORE_BUILTIN", "The built-in store has no endpoint or secret");
            return new StoreConfig(existing.Endpoint, existing.Collection, "");
        }
        if (!registry.Supports(kind)) throw new PreconditionException("KNOWLEDGE_STORE_KIND", $"Vector store kind {kind} is not available on this node");
        var secret = c.Secret.Length > 0 ? c.Secret
            : existing is { Secret: { } sealedSecret, KeyVersion: { } version } ? box.Open(sealedSecret, version, existing.Id) : "";
        var config = StoreInput.Resolve(kind, c.Endpoint, c.Collection, secret);
        if (kind == StoreKinds.PgVector && await StoreLocation.IsMainDatabaseAsync(secret, sources.Write.ConnectionString, ct))
            throw new InvalidArgumentException("KNOWLEDGE_STORE_SAME_LOCATION", "An external Postgres store cannot point at the main database; use the built-in store");
        if (workspace is not null) await guard.CheckAsync(kind, config.Endpoint, config.Secret, ct);
        return config;
    }

    private async Task MakeDefaultAsync(Guid storeId, CancellationToken ct)
    {
        if (!user.IsInstanceAdmin && !user.IsSystem) throw new ForbiddenException("IAM_INSTANCE_ADMIN_ONLY", "Only instance administrators choose the default store");
        var now = clock.UtcNow;
        await db.PinDefaultStoreAsync(storeId, now, ct);
        await db.ClearDefaultStoreAsync(storeId, now, ct);
    }
}
