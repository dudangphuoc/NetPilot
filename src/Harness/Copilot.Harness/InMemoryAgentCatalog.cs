namespace Copilot.Harness;

/// <summary>Agents declared in code or configuration; "key" picks the highest version, "key@n" a fixed one.</summary>
public sealed class InMemoryAgentCatalog(IEnumerable<AgentDefinition> definitions) : IAgentCatalog
{
    private readonly AgentDefinition[] _definitions = [.. definitions];

    public ValueTask<AgentDefinition?> GetAsync(string agentRef, Guid? workspaceId, CancellationToken cancellationToken)
    {
        var at = agentRef.IndexOf('@');
        var key = at < 0 ? agentRef : agentRef[..at];
        var version = at < 0 ? (int?)null : int.TryParse(agentRef[(at + 1)..], out var v) ? v : -1;
        var match = _definitions.Where(d => d.Key == key && (version is null || d.Version == version)).MaxBy(d => d.Version);
        return ValueTask.FromResult(match);
    }
}
