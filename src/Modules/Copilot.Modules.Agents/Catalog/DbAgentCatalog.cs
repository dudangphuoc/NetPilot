using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Agents.Definitions;
using Copilot.Modules.Agents.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Agents.Catalog;

/// <summary>Workspace agents from the database (published, "@n", "@draft") with templates as partials; code
/// built-ins answer when the workspace has no agent of that key.</summary>
public sealed class DbAgentCatalog(IServiceScopeFactory scopes, IEnumerable<AgentDefinition> builtins) : IAgentCatalog
{
    private readonly InMemoryAgentCatalog _builtins = new(builtins);

    public ValueTask<AgentDefinition?> GetAsync(string agentRef, Guid? workspaceId, CancellationToken cancellationToken) =>
        GetAsync(agentRef, workspaceId, new Dictionary<string, int>(), cancellationToken);

    /// <summary>templatePins (an environment's, C-33) choose template versions; other templates use their latest.</summary>
    public async ValueTask<AgentDefinition?> GetAsync(string agentRef, Guid? workspaceId, IReadOnlyDictionary<string, int> templatePins,
        CancellationToken cancellationToken)
    {
        var builtin = await _builtins.GetAsync(agentRef, null, cancellationToken);
        if (workspaceId is not { } ws) return builtin;
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IReadSession>();
        var templates = templatePins.Count == 0 ? await db.LatestTemplatesAsync(ws, cancellationToken) : Pinned(await db.TemplateVersionsAsync(ws, cancellationToken), templatePins);
        if (await AgentRef.LoadAsync(db, ws, agentRef, cancellationToken) is { } row) return ToDefinition(row, templates);
        return builtin is null ? null : WithWorkspaceTemplates(builtin, templates);
    }

    private static List<TemplateRow> Pinned(List<TemplateRow> all, IReadOnlyDictionary<string, int> pins) =>
        [.. all.GroupBy(t => t.Key).Select(g => pins.TryGetValue(g.Key, out var v) && g.FirstOrDefault(t => t.Version == v) is { } p ? p : g.MaxBy(t => t.Version)!)];

    /// <summary>A built-in agent's default partials (version 0) overridden by the workspace's latest templates.</summary>
    private static AgentDefinition WithWorkspaceTemplates(AgentDefinition builtin, List<TemplateRow> templates)
    {
        var partials = new Dictionary<string, string>(builtin.Partials ?? new Dictionary<string, string>());
        var versions = partials.Keys.ToDictionary(k => k, _ => 0);
        foreach (var t in templates) (partials[t.Key], versions[t.Key]) = (t.Body, t.Version);
        return builtin with { Partials = partials, PartialVersions = versions };
    }

    private static AgentDefinition ToDefinition(AgentRow row, List<TemplateRow> templates)
    {
        var spec = AgentRules.Deserialize(row.Spec);
        return new AgentDefinition(row.Key, row.Version, row.Name, spec.Instructions, spec.Variables ?? [], spec.Tools, spec.AllowClientTools,
            new AgentLimits(spec.MaxSteps, spec.ToolTimeoutSeconds), spec.Tier, templates.ToDictionary(t => t.Key, t => t.Body),
            PartialVersions: templates.ToDictionary(t => t.Key, t => t.Version));
    }
}
