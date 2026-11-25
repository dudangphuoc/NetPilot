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

    public async ValueTask<AgentDefinition?> GetAsync(string agentRef, Guid? workspaceId, CancellationToken cancellationToken)
    {
        if (workspaceId is { } ws)
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<IReadSession>();
            if (await AgentRef.LoadAsync(db, ws, agentRef, cancellationToken) is { } row)
                return ToDefinition(row, await db.LatestTemplatesAsync(ws, cancellationToken));
        }
        return await _builtins.GetAsync(agentRef, null, cancellationToken);
    }

    private static AgentDefinition ToDefinition(AgentRow row, List<TemplateRow> templates)
    {
        var spec = AgentRules.Deserialize(row.Spec);
        return new AgentDefinition(row.Key, row.Version, row.Name, spec.Instructions, spec.Variables ?? [], spec.Tools, spec.AllowClientTools,
            new AgentLimits(spec.MaxSteps, spec.ToolTimeoutSeconds), spec.Tier, templates.ToDictionary(t => t.Key, t => t.Body));
    }
}
