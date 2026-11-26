using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Agents.Persistence;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Agents.Environments;

/// <summary>dev and prod of a workspace (pins, effective values) and the versions that can be pinned (S-06).</summary>
[Access(AccessKind.Authenticated)]
public sealed record GetEnvironmentsQuery(Guid WorkspaceId) : IQuery<EnvironmentsView>;

/// <summary>Handles <see cref="GetEnvironmentsQuery"/>.</summary>
public sealed class GetEnvironmentsQueryHandler(IReadSession db, WorkspaceAuthorizer auth, IPolicyVersions policies)
    : IQueryHandler<GetEnvironmentsQuery, EnvironmentsView>
{
    public async ValueTask<EnvironmentsView> Handle(GetEnvironmentsQuery q, CancellationToken ct)
    {
        await auth.RequireAsync(q.WorkspaceId, "workspace.read", ct);
        var agents = await db.ListAgentsAsync(q.WorkspaceId, ct);
        var templates = (await db.TemplateVersionsAsync(q.WorkspaceId, ct)).GroupBy(t => t.Key).Select(g => new TemplateChoice(g.Key, [.. g.Select(t => t.Version)])).ToList();
        var latest = await policies.LatestAsync(q.WorkspaceId, ct);
        var rows = await db.ListEnvironmentsAsync(q.WorkspaceId, ct);
        var states = new[] { RunEnvironment.Dev, RunEnvironment.Prod }.Select(name =>
        {
            var row = rows.FirstOrDefault(r => r.Name == name);
            var settings = row is null ? new EnvironmentSettings() : DbRunEnvironments.Parse(row.Settings);
            return new EnvironmentState(name, settings, EnvironmentRules.Effective(settings, agents, templates, latest), row?.UpdatedBy, row?.UpdatedAt, row?.PromotedAt);
        }).ToList();
        return new EnvironmentsView(states, agents, templates, latest);
    }
}
