using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Knowledge.Commands;

[RequiresPermission("workspace.read")]
public sealed record SaveConnectorCommand(Guid WorkspaceId, ConnectorDraft Draft) : ICommand<ConnectorView>;

public sealed class SaveConnectorCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, WorkspaceAuthorizer auth, SecretBox box, ConnectorDrafts drafts)
    : ICommandHandler<SaveConnectorCommand, ConnectorView>
{
    public async ValueTask<ConnectorView> Handle(SaveConnectorCommand c, CancellationToken ct)
    {
        var d = c.Draft;
        var existing = d.Id is { } id ? await ConnectorAccess.LoadAsync(db, user, auth, c.WorkspaceId, id, ct) : null;
        var (kind, scope, owner) = await IdentityAsync(c.WorkspaceId, d, existing, ct);
        var config = ConnectorConfig.Normalize(d.Config);
        var timezone = d.Timezone.Trim().Length > 0 ? d.Timezone.Trim() : "UTC";
        await drafts.ValidateAsync(kind, scope, d.Name, config, d.Secret, d.Secret.Length > 0 || existing?.Secret is not null, d.Cron.Trim(), timezone,
            d.MaxDocuments, ct);
        if (existing?.Secret is not null && d.Secret.Length == 0) drafts.RequireSameHosts(kind, ConnectorConfig.Parse(existing.Config), config);
        var connectorId = existing?.Id ?? Ids.New();
        var secret = d.Secret.Length > 0 ? box.Seal(d.Secret, connectorId) : null;
        int? version = secret is null ? null : box.CurrentVersion;
        var now = clock.UtcNow;
        var next = existing is not null && existing.Cron == d.Cron.Trim() && existing.Timezone == timezone
            ? existing.NextRunAt : ConnectorSchedule.NextOffset(d.Cron.Trim(), timezone, now);
        var json = ConnectorConfig.Serialize(config);
        if (existing is null)
            await db.InsertConnectorAsync(connectorId, c.WorkspaceId, kind, scope, d.Name.Trim(), json, secret, version, ConnectorConfig.Hint(d.Secret), d.Cron.Trim(),
                timezone, d.Enabled, d.KeepDeleted, d.MaxDocuments, owner, user.RequireUser(), next, now, ct);
        else
            await db.UpdateConnectorAsync(c.WorkspaceId, connectorId, d.Name.Trim(), json, d.Cron.Trim(), timezone, d.Enabled, d.KeepDeleted, d.MaxDocuments, next,
                secret, version, ConnectorConfig.Hint(d.Secret), !ConnectorConfig.Same(ConnectorConfig.Parse(existing.Config), config), now, ct);
        var row = await db.GetConnectorAsync(c.WorkspaceId, connectorId, ct) ?? throw ConnectorAccess.NotFound();
        return (await ConnectorViews.BuildAsync(db, c.WorkspaceId, [row], now, ct))[0];
    }

    private async Task<(string Kind, string Scope, Guid? Owner)> IdentityAsync(Guid workspaceId, ConnectorDraft d, ConnectorRow? existing, CancellationToken ct)
    {
        var userId = user.RequireUser();
        if (existing is not null)
        {
            if (d.Kind.Trim().Length > 0 && d.Kind.Trim() != existing.Kind)
                throw new InvalidArgumentException("KNOWLEDGE_CONNECTOR_KIND", "The kind of a connector cannot change; create a new connector");
            if (d.Scope.Trim().Length > 0 && d.Scope.Trim() != existing.Scope)
                throw new InvalidArgumentException("VALIDATION_FAILED", "scope: the scope of a connector cannot change");
            return (existing.Kind, existing.Scope, existing.OwnerUserId);
        }
        var scope = d.Scope.Trim().Length > 0 ? d.Scope.Trim() : ConnectorScopes.Workspace;
        Guid? owner = scope == ConnectorScopes.Private ? userId : null;
        await ConnectorAccess.RequireAsync(user, auth, workspaceId, scope, owner, ct);
        return (d.Kind.Trim(), scope, owner);
    }
}
