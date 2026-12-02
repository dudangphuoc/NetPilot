using Copilot.Data;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Knowledge.Connectors;

public sealed class ConnectorPurger(IServiceScopeFactory scopes, ConnectorDocuments documents, IClock clock)
{
    private const int Batch = 200;

    public async Task<int> PurgeOnceAsync(CancellationToken ct)
    {
        var lease = Ids.New();
        ClaimedConnector? claimed;
        await using (var scope = scopes.CreateAsyncScope())
            claimed = await scope.ServiceProvider.GetRequiredService<IWriteSession>().ClaimConnectorPurgeAsync(clock.UtcNow, lease, ct);
        if (claimed is null) return 0;
        var done = false;
        var deleted = 0;
        try
        {
            List<ConnectorSourceRow> batch;
            await using (var scope = scopes.CreateAsyncScope())
                batch = await scope.ServiceProvider.GetRequiredService<IReadSession>().ConnectorSourcesAsync(claimed.WorkspaceId, claimed.Id, Batch, ct);
            foreach (var source in batch)
                if (await documents.DeleteAsync(claimed.WorkspaceId, claimed.Id, source, ct)) deleted++;
            done = batch.Count == 0;
            return deleted;
        }
        finally
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IWriteSession>().ReleaseConnectorPurgeAsync(claimed.WorkspaceId, claimed.Id, lease, done, clock.UtcNow,
                CancellationToken.None);
        }
    }
}
