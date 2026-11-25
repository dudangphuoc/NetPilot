using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Governance.Persistence;
using Copilot.Modules.Governance.Policies;
using Copilot.Modules.Governance.Runtime;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Governance.Commands;

/// <summary>Replace the workspace policy pack (new version, YAML checked before saving, audited).</summary>
[RequiresPermission("gov.write")]
public sealed record SetPolicyCommand(Guid WorkspaceId, string Yaml) : ICommand<int>;

/// <summary>Handles <see cref="SetPolicyCommand"/>.</summary>
public sealed class SetPolicyCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, AuditLog audit) : ICommandHandler<SetPolicyCommand, int>
{
    public async ValueTask<int> Handle(SetPolicyCommand c, CancellationToken ct)
    {
        if (c.Yaml.Length is 0 or > 100_000) throw new ValidationException(new Dictionary<string, string> { ["yaml"] = "1–100 000 characters" });
        var policy = PolicyYaml.Parse(c.Yaml);
        var version = await db.MaxPolicyVersionAsync(c.WorkspaceId, ct) + 1;
        await db.InsertPolicyAsync(Ids.New(), c.WorkspaceId, version, c.Yaml, user.UserId, clock.UtcNow, ct);
        await audit.WriteAsync(db, c.WorkspaceId, user.UserId, "gov.PolicyChanged", policy.Name,
            new JsonObject { ["version"] = version, ["rules"] = policy.Rules.Count, ["default_action"] = policy.DefaultAction.ToString() }, ct);
        return version;
    }
}
