namespace Copilot.Harness;

/// <summary>Resolves an agent reference ("key" or "key@version") to its definition.</summary>
public interface IAgentCatalog
{
    ValueTask<AgentDefinition?> GetAsync(string agentRef, CancellationToken cancellationToken);
}
