namespace Copilot.Harness;

public interface IAgentCatalog
{
    ValueTask<AgentDefinition?> GetAsync(string agentRef, Guid? workspaceId, CancellationToken cancellationToken);

    ValueTask<AgentDefinition?> GetAsync(string agentRef, Guid? workspaceId, IReadOnlyDictionary<string, int> templatePins, CancellationToken cancellationToken) =>
        GetAsync(agentRef, workspaceId, cancellationToken);
}
