using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Knowledge.Commands;

[RequiresPermission("workspace.read")]
public sealed record TestConnectorQuery(Guid WorkspaceId, ConnectorDraft Draft, bool ScheduleOnly) : IQuery<ConnectorTest>;

public sealed class TestConnectorQueryHandler(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth, SecretBox box, ConnectorDrafts drafts,
    ConnectorHostGuard guard, ConnectorOptions options, IClock clock, ILogger<TestConnectorQueryHandler> log) : IQueryHandler<TestConnectorQuery, ConnectorTest>
{
    private const int SampleSize = 5;

    public async ValueTask<ConnectorTest> Handle(TestConnectorQuery q, CancellationToken ct)
    {
        var d = q.Draft;
        var timezone = d.Timezone.Trim().Length > 0 ? d.Timezone.Trim() : "UTC";
        if (q.ScheduleOnly) return Schedule(d.Cron.Trim(), timezone);
        var existing = d.Id is { } id ? await ConnectorAccess.LoadAsync(db, user, auth, q.WorkspaceId, id, ct) : null;
        var kind = existing?.Kind ?? d.Kind.Trim();
        var scope = existing?.Scope ?? (d.Scope.Trim().Length > 0 ? d.Scope.Trim() : ConnectorScopes.Workspace);
        if (existing is null) await ConnectorAccess.RequireAsync(user, auth, q.WorkspaceId, scope, scope == ConnectorScopes.Private ? user.UserId : null, ct);
        var config = ConnectorConfig.Normalize(d.Config);
        try
        {
            if (existing?.Secret is not null && d.Secret.Length == 0) drafts.RequireSameHosts(kind, ConnectorConfig.Parse(existing.Config), config);
        }
        catch (AppException e) { return Failed(ConnectorErrors.Describe(e)); }
        var secret = d.Secret.Length > 0 ? d.Secret
            : existing is { Secret: { } sealedSecret, KeyVersion: { } version } ? box.Open(sealedSecret, version, existing.Id) : "";
        try
        {
            await drafts.ValidateAsync(kind, scope, d.Name.Trim().Length > 0 ? d.Name : kind, config, d.Secret, secret.Length > 0, d.Cron.Trim(), timezone,
                d.MaxDocuments, ct);
        }
        catch (AppException e) { return Failed(ConnectorErrors.Describe(e)); }
        var runs = ConnectorSchedule.Preview(d.Cron.Trim(), timezone, clock.UtcNow, 3);
        if (kind == ConnectorKinds.Push) return new ConnectorTest(true, "push connectors receive documents through UpsertDocument", [], runs);
        return await ScanAsync(q.WorkspaceId, existing?.Id ?? Guid.Empty, kind, scope, config, secret, runs, ct);
    }

    private ConnectorTest Schedule(string cron, string timezone)
    {
        try
        {
            ConnectorSchedule.Validate(cron, timezone, clock.UtcNow, options.MinIntervalMinutes);
            return new ConnectorTest(true, "", [], ConnectorSchedule.Preview(cron, timezone, clock.UtcNow, 3));
        }
        catch (AppException e) { return Failed(ConnectorErrors.Describe(e)); }
    }

    private async Task<ConnectorTest> ScanAsync(Guid workspaceId, Guid connectorId, string kind, string scope, Dictionary<string, string> config, string secret,
        List<DateTimeOffset> runs, CancellationToken ct)
    {
        List<string> sample = [];
        try
        {
            using var http = ConnectorHttp.Create(scope == ConnectorScopes.Instance ? null : guard.Guard);
            var session = new ConnectorSession(connectorId, workspaceId, config, secret, "", new Dictionary<string, string>(), ConnectorConfig.Extensions(config), http,
                options.Limits);
            await foreach (var entry in drafts.Provider(kind)!.ScanAsync(session, new ConnectorScan(), ct))
            {
                sample.Add(entry.ExternalId);
                if (sample.Count == SampleSize) break;
            }
            return new ConnectorTest(true, sample.Count == 0 ? "the source lists no documents" : "", sample, runs);
        }
        catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            log.LogWarning(e, "testing a knowledge connector of workspace {Workspace} failed", workspaceId);
            return Failed(ConnectorHttp.HostError(e) is { } host ? $"{host.Reason}: {host.Message}" : ConnectorErrors.Source);
        }
    }

    private static ConnectorTest Failed(string message) => new(false, message.Length > 300 ? message[..300] : message, [], []);
}
