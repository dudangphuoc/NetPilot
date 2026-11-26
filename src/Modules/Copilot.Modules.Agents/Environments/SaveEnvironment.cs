using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Agents.Persistence;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Agents.Environments;

/// <summary>Replace an environment's pins. dev: agent.write (builders); prod: workspace.manage (admins).</summary>
[Access(AccessKind.Authenticated)]
public sealed record SaveEnvironmentCommand(Guid WorkspaceId, string Name, EnvironmentSettings Settings) : ICommand<bool>;

/// <summary>Handles <see cref="SaveEnvironmentCommand"/>.</summary>
public sealed class SaveEnvironmentCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, WorkspaceAuthorizer auth, IPolicyVersions policies,
    DbRunEnvironments cache) : ICommandHandler<SaveEnvironmentCommand, bool>
{
    public async ValueTask<bool> Handle(SaveEnvironmentCommand c, CancellationToken ct)
    {
        EnvironmentRules.RequireName(c.Name);
        await auth.RequireAsync(c.WorkspaceId, c.Name == RunEnvironment.Prod ? "workspace.manage" : "agent.write", ct);
        await EnvironmentRules.ValidateAsync(db, c.WorkspaceId, c.Settings, await policies.LatestAsync(c.WorkspaceId, ct), ct);
        await db.UpsertEnvironmentAsync(c.WorkspaceId, c.Name, EnvironmentRules.Serialize(c.Settings), user.UserId, false, clock.UtcNow, ct);
        cache.Forget(c.WorkspaceId, c.Name);
        return true;
    }
}
