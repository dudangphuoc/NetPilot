using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Knowledge.Connectors;

public sealed class ConnectorRunner(IServiceScopeFactory scopes, IEnumerable<IConnectorSource> sources, ConnectorDocuments documents, SecretBox box,
    ConnectorHostGuard guard, ConnectorOptions options, IClock clock, ILogger<ConnectorRunner> log)
{
    private static readonly TimeSpan HoldEvery = TimeSpan.FromSeconds(5);

    public async Task<ConnectorClaim?> ClaimAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        var lease = Ids.New();
        var now = clock.UtcNow;
        await db.BeginAsync(ct);
        await db.AcquireConnectorLockAsync(ct);
        var claimed = await db.ClaimConnectorAsync(now, lease, Math.Max(1, options.WorkspaceConcurrency), ct);
        if (claimed is null)
        {
            await db.CommitAsync(ct);
            return null;
        }
        await db.InterruptConnectorRunsAsync(claimed.WorkspaceId, claimed.Id, now, ct);
        var runId = Ids.New();
        await db.InsertConnectorRunAsync(runId, claimed.Id, claimed.WorkspaceId, claimed.RunRequestedAt is null ? "schedule" : "manual", now, ct);
        await db.CommitAsync(ct);
        return new ConnectorClaim(claimed.WorkspaceId, claimed.Id, lease, runId);
    }

    public async Task<ConnectorRunRow> RunAsync(Guid workspaceId, Guid connectorId, Guid leaseId, Guid runId, CancellationToken ct)
    {
        var run = await ReadAsync(db => db.GetConnectorRunAsync(workspaceId, runId, CancellationToken.None))
            ?? throw new InvalidOperationException($"connector run {runId} does not exist");
        ConnectorRow? connector = null;
        ConnectorRunContext? context = null;
        string status, error;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(options.RunTimeout);
        try
        {
            connector = await ReadAsync(db => db.GetConnectorAsync(workspaceId, connectorId, deadline.Token)) ?? throw ConnectorErrors.Interrupted("the connector was deleted");
            context = await ContextAsync(connector, leaseId, deadline.Token);
            await SyncAsync(context, deadline.Token);
            (status, error) = (context.Tally.Status, context.Tally.Error());
        }
        catch (Exception e)
        {
            var reason = ct.IsCancellationRequested ? "KNOWLEDGE_CONNECTOR_INTERRUPTED: the node is stopping"
                : deadline.IsCancellationRequested ? $"KNOWLEDGE_CONNECTOR_LIMIT: the run took longer than {(int)options.RunTimeout.TotalMinutes} minutes; nothing was deleted"
                : ConnectorErrors.Describe(e);
            log.LogWarning(e, "knowledge connector {Connector} run {Run} failed", connectorId, runId);
            (status, error) = ("failed", context?.Tally.Error(reason) ?? reason);
        }
        return await FinishAsync(workspaceId, connectorId, leaseId, run, connector, context, status, error);
    }

    private async Task<ConnectorRunContext> ContextAsync(ConnectorRow connector, Guid lease, CancellationToken ct)
    {
        var existing = await documents.ExistingAsync(connector.WorkspaceId, connector.Id, connector.ContextPackId, int.MaxValue, ct);
        var cap = Math.Max(1, options.MaxDocuments);
        var max = connector.MaxDocuments > 0 ? Math.Min(connector.MaxDocuments, cap) : cap;
        return new ConnectorRunContext(connector, lease, existing.ToDictionary(s => s.ExternalId, StringComparer.Ordinal), max);
    }

    private async Task SyncAsync(ConnectorRunContext run, CancellationToken ct)
    {
        var connector = run.Connector;
        var provider = sources.FirstOrDefault(s => s.Kind == connector.Kind)
            ?? throw new InvalidOperationException($"KNOWLEDGE_CONNECTOR_KIND: {connector.Kind} connectors do not run on a schedule");
        var config = ConnectorConfig.Parse(connector.Config);
        using var http = ConnectorHttp.Create(connector.Scope == ConnectorScopes.Instance ? null : guard.Guard);
        var secret = connector is { Secret: { } sealedSecret, KeyVersion: { } version } ? box.Open(sealedSecret, version, connector.Id) : "";
        var versions = run.Existing.ToDictionary(p => p.Key, p => p.Value.Version, StringComparer.Ordinal);
        var session = new ConnectorSession(connector.Id, connector.WorkspaceId, config, secret, connector.Cursor, versions, ConnectorConfig.Extensions(config), http,
            options.Limits);
        await foreach (var entry in provider.ScanAsync(session, run.Scan, ct))
        {
            run.Seen.Add(entry.ExternalId);
            var outcome = await DocumentAsync(run, entry, ct);
            await HoldAsync(run, outcome is DocumentOutcome.Added or DocumentOutcome.Updated, ct);
            if (run.Tally.Changed < run.MaxDocuments) continue;
            run.Tally.Note($"KNOWLEDGE_CONNECTOR_LIMIT: reached {run.MaxDocuments} documents; the rest syncs on the next run");
            return;
        }
        if (run.Scan.Unchanged) return;
        if (run.Scan.Truncated)
        {
            run.Tally.Note("KNOWLEDGE_CONNECTOR_LIMIT: the source lists more documents than one run reads; nothing was deleted");
            return;
        }
        await MirrorAsync(run, ct);
    }

    private async Task<DocumentOutcome?> DocumentAsync(ConnectorRunContext run, ConnectorEntry entry, CancellationToken ct)
    {
        try
        {
            var document = new ConnectorDocument(entry.ExternalId, entry.Name, MediaTypes.Normalize("", entry.Name), entry.Version, entry.ReadAsync);
            var sync = await documents.SyncAsync(run.Connector, document, run.Existing.GetValueOrDefault(entry.ExternalId), ct);
            run.Tally.Count(sync.Outcome);
            return sync.Outcome;
        }
        catch (Exception e) when (e is not ResourceExhaustedException && !ct.IsCancellationRequested)
        {
            log.LogInformation(e, "knowledge connector {Connector} document failed", run.Connector.Id);
            run.Tally.Fail(entry.ExternalId, ConnectorErrors.Describe(e));
            return null;
        }
    }

    private async Task MirrorAsync(ConnectorRunContext run, CancellationToken ct)
    {
        if (run.Seen.Count == 0 && run.Existing.Count > 0)
        {
            run.Tally.Note("KNOWLEDGE_CONNECTOR_EMPTY: the source listed no documents; nothing was deleted");
            return;
        }
        if (run.Connector.KeepDeleted) return;
        foreach (var gone in run.Existing.Values.Where(s => !run.Seen.Contains(s.ExternalId)).ToList())
        {
            await HoldAsync(run, true, ct);
            if (await documents.DeleteAsync(run.Connector.WorkspaceId, run.Connector.Id, run.Connector.ContextPackId, gone, ct)) run.Tally.Deleted++;
        }
    }

    private async Task HoldAsync(ConnectorRunContext run, bool wrote, CancellationToken ct)
    {
        if (!wrote && run.SinceHold.Elapsed < HoldEvery) return;
        var held = await WriteAsync(db => db.HoldConnectorLeaseAsync(run.Connector.WorkspaceId, run.Connector.Id, run.Lease, clock.UtcNow, ct));
        if (held == 0) throw ConnectorErrors.Interrupted("the lease was taken over or the connector was deleted");
        run.SinceHold.Restart();
    }

    private async Task<ConnectorRunRow> FinishAsync(Guid workspaceId, Guid connectorId, Guid lease, ConnectorRunRow run, ConnectorRow? connector,
        ConnectorRunContext? context, string status, string error)
    {
        var now = clock.UtcNow;
        DateTimeOffset? next = null;
        if (connector is not null)
            try { next = ConnectorSchedule.NextOffset(connector.Cron, connector.Timezone, now); }
            catch (InvalidArgumentException e) { log.LogWarning(e, "knowledge connector {Connector} has an invalid schedule", connectorId); }
        var tally = context?.Tally ?? new ConnectorTally();
        var cursor = context?.Scan.Cursor ?? "";
        await WriteAsync(db => db.FinishConnectorRunAsync(workspaceId, connectorId, run.Id, lease, status, cursor, tally.Added, tally.Updated, tally.Deleted,
            tally.Skipped, tally.Failed, error, next, run.StartedAt, now, CancellationToken.None));
        await WriteAsync(db => db.TrimConnectorRunsAsync(workspaceId, connectorId, CancellationToken.None));
        return await ReadAsync(db => db.GetConnectorRunAsync(workspaceId, run.Id, CancellationToken.None)) ?? run;
    }

    private async Task<T> ReadAsync<T>(Func<IReadSession, Task<T>> body)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await body(scope.ServiceProvider.GetRequiredService<IReadSession>());
    }

    private async Task<T> WriteAsync<T>(Func<IWriteSession, Task<T>> body)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await body(scope.ServiceProvider.GetRequiredService<IWriteSession>());
    }
}
