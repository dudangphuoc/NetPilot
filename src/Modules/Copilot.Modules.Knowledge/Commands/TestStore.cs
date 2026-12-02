using System.Diagnostics;
using Copilot.Cqrs;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Stores;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Knowledge.Commands;

[Access(AccessKind.Authenticated, "knowledge.manage")]
public sealed record TestStoreQuery(Guid? WorkspaceId, Guid StoreId) : IQuery<StoreTest>;

public sealed class TestStoreQueryHandler(VectorStoreRegistry registry, ICurrentUser user, WorkspaceAuthorizer auth, ILogger<TestStoreQueryHandler> log) : IQueryHandler<TestStoreQuery, StoreTest>
{
    public async ValueTask<StoreTest> Handle(TestStoreQuery q, CancellationToken ct)
    {
        var workspace = StoreAccess.Workspace(q.WorkspaceId);
        await StoreAccess.RequireAsync(user, auth, workspace, "knowledge.manage", ct);
        var row = await registry.LoadAsync(q.StoreId, ct);
        if (row.WorkspaceId is { } owner && owner != workspace) throw new NotFoundException("KNOWLEDGE_STORE_NOT_FOUND", "No such vector store");
        var clock = Stopwatch.StartNew();
        IVectorStore? store = null;
        try
        {
            store = await registry.OpenAsync(row, ct);
            await store.EnsureAsync(ct);
            await store.CountAsync(workspace ?? Guid.Empty, ct);
            return new StoreTest(true, "", (int)clock.ElapsedMilliseconds);
        }
        catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            log.LogWarning(e, "testing knowledge store {Store} failed", q.StoreId);
            var message = e is AppException app ? $"{app.Reason}: {app.Message}" : "KNOWLEDGE_STORE_UNREACHABLE: could not connect to or authenticate with the store";
            return new StoreTest(false, message.Length > 300 ? message[..300] : message, (int)clock.ElapsedMilliseconds);
        }
        finally
        {
            if (store is not null) VectorStoreRegistry.Release(store);
        }
    }
}
