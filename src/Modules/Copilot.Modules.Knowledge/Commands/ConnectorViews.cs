using Copilot.Data;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

public static class ConnectorViews
{
    private static readonly TimeSpan LeaseLife = TimeSpan.FromMinutes(10);

    public static async Task<List<ConnectorView>> BuildAsync(IReadSession db, Guid workspaceId, List<ConnectorRow> rows, DateTimeOffset now, CancellationToken ct)
    {
        if (rows.Count == 0) return [];
        var runs = (await db.LatestConnectorRunsAsync(workspaceId, [.. rows.Select(r => r.Id)], ct)).ToDictionary(r => r.ConnectorId);
        return [.. rows.Select(r => new ConnectorView(r.Id, r.WorkspaceId, r.Name, r.Kind, r.Scope, ConnectorConfig.Parse(r.Config), r.SecretHint, r.Secret is not null,
            r.Cron, r.Timezone, r.Enabled, r.KeepDeleted, r.MaxDocuments, r.OwnerUserId, r.NextRunAt, r.LeaseId is not null && r.LockedAt > now - LeaseLife,
            runs.GetValueOrDefault(r.Id), r.Documents, r.CreatedAt, r.UpdatedAt, r.Target, r.ContextPackId))];
    }
}
