using System.Text.Json.Nodes;
using Copilot.Data;
using Copilot.Modules.Governance.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Governance.Runtime;

/// <summary>Appends to gov.audit: in a command pass its IWriteSession (commits with the change); elsewhere the
/// standalone overload (own connection, best effort).</summary>
public sealed class AuditLog(IServiceScopeFactory scopes, IClock clock, ILogger<AuditLog> log)
{
    public Task WriteAsync(IWriteSession db, Guid? workspaceId, Guid? actor, string action, string target, JsonObject detail, CancellationToken ct) =>
        db.InsertAuditAsync(Ids.New(), clock.UtcNow, workspaceId, actor, action, target, detail.ToJsonString(), ct);

    public async Task WriteAsync(Guid? workspaceId, Guid? actor, string action, string target, JsonObject detail)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await WriteAsync(scope.ServiceProvider.GetRequiredService<IWriteSession>(), workspaceId, actor, action, target, detail, CancellationToken.None);
        }
        catch (Npgsql.NpgsqlException e)
        {
            log.LogError("audit not written ({Action} {Target}): {Error}", action, target, e.Message);
        }
    }
}
