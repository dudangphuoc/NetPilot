using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Governance.Persistence;
using Copilot.Modules.Governance.Runtime;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Governance.Commands;

/// <summary>Turn a kill switch on/off: a workspace (gov.write) or the whole instance (instance admin). While on, new
/// runs fail with GOV_KILL_SWITCH and every tool call is denied.</summary>
[Access(AccessKind.Authenticated)]
public sealed record SetKillSwitchCommand(Guid? WorkspaceId, bool Active, string Reason) : ICommand<bool>;

/// <summary>Handles <see cref="SetKillSwitchCommand"/>.</summary>
public sealed class SetKillSwitchCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, WorkspaceAuthorizer auth, AuditLog audit)
    : ICommandHandler<SetKillSwitchCommand, bool>
{
    public async ValueTask<bool> Handle(SetKillSwitchCommand c, CancellationToken ct)
    {
        if (c.Reason.Trim().Length is 0 or > 500) throw new ValidationException(new Dictionary<string, string> { ["reason"] = "1–500 characters" });
        if (c.WorkspaceId is { } ws) await auth.RequireAsync(ws, "gov.write", ct);
        else if (!user.IsSystem && (!user.IsInstanceAdmin || user.KeyWorkspaceId is not null))
            throw new ForbiddenException("GOV_FORBIDDEN", "Only an instance admin controls the instance kill switch");
        await db.UpsertKillSwitchAsync(Ids.New(), c.WorkspaceId, c.Active, c.Reason.Trim(), user.UserId, clock.UtcNow, ct);
        await audit.WriteAsync(db, c.WorkspaceId, user.UserId, c.Active ? "gov.KillSwitchOn" : "gov.KillSwitchOff", c.WorkspaceId?.ToString() ?? "instance",
            new JsonObject { ["reason"] = c.Reason.Trim() }, ct);
        return true;
    }
}
