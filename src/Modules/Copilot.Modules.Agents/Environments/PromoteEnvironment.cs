using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Agents.Persistence;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Agents.Environments;

/// <summary>dev → prod: prod pins exactly what dev runs now (dev's effective versions, limits, budget, models, flags);
/// workspace admins only. Returns the new prod settings.</summary>
[Access(AccessKind.Authenticated)]
public sealed record PromoteEnvironmentCommand(Guid WorkspaceId) : ICommand<EnvironmentSettings>;

/// <summary>Handles <see cref="PromoteEnvironmentCommand"/>.</summary>
public sealed class PromoteEnvironmentCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, WorkspaceAuthorizer auth, IPolicyVersions policies,
    DbRunEnvironments cache) : ICommandHandler<PromoteEnvironmentCommand, EnvironmentSettings>
{
    public async ValueTask<EnvironmentSettings> Handle(PromoteEnvironmentCommand c, CancellationToken ct)
    {
        await auth.RequireAsync(c.WorkspaceId, "workspace.manage", ct);
        var agents = await db.ListAgentsAsync(c.WorkspaceId, ct);
        var templates = (await db.TemplateVersionsAsync(c.WorkspaceId, ct)).GroupBy(t => t.Key).Select(g => new TemplateChoice(g.Key, [.. g.Select(t => t.Version)])).ToList();
        var latest = await policies.LatestAsync(c.WorkspaceId, ct);
        var dev = await db.GetEnvironmentAsync(c.WorkspaceId, RunEnvironment.Dev, ct) is { } row ? DbRunEnvironments.Parse(row.Settings) : new EnvironmentSettings();
        var prod = EnvironmentRules.Effective(dev, agents, templates, latest);
        await db.UpsertEnvironmentAsync(c.WorkspaceId, RunEnvironment.Prod, EnvironmentRules.Serialize(prod), user.UserId, true, clock.UtcNow, ct);
        cache.Forget(c.WorkspaceId, RunEnvironment.Prod);
        return prod;
    }
}
