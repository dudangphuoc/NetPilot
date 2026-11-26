namespace Copilot.Harness;

/// <summary>Resolves an agent reference ("key", "key@version", "key@draft") in a workspace (null: built-in agents
/// only) to its definition.</summary>
public interface IAgentCatalog
{
    ValueTask<AgentDefinition?> GetAsync(string agentRef, Guid? workspaceId, CancellationToken cancellationToken);

    /// <summary>Same, with template versions an environment pins (C-33); catalogs without templates ignore them.</summary>
    ValueTask<AgentDefinition?> GetAsync(string agentRef, Guid? workspaceId, IReadOnlyDictionary<string, int> templatePins, CancellationToken cancellationToken) =>
        GetAsync(agentRef, workspaceId, cancellationToken);
}
