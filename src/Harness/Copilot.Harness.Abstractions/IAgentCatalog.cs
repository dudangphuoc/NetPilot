namespace Copilot.Harness;

/// <summary>Resolves an agent reference ("key", "key@version", "key@draft") in a workspace (null: built-in agents
/// only) to its definition.</summary>
public interface IAgentCatalog
{
    ValueTask<AgentDefinition?> GetAsync(string agentRef, Guid? workspaceId, CancellationToken cancellationToken);
}
