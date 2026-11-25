using Copilot.Data;
using Copilot.Modules.Agents.Persistence;

namespace Copilot.Modules.Agents.Definitions;

/// <summary>Parses "key", "key@n", "key@draft" and loads that row.</summary>
public static class AgentRef
{
    public static (string Key, string? Selector) Parse(string agentRef)
    {
        var at = agentRef.IndexOf('@');
        return at < 0 ? (agentRef, null) : (agentRef[..at], agentRef[(at + 1)..]);
    }

    public static async Task<AgentRow?> LoadAsync(IReadSession db, Guid workspaceId, string agentRef, CancellationToken ct)
    {
        var (key, selector) = Parse(agentRef);
        return selector switch
        {
            null => await db.GetPublishedAsync(workspaceId, key, null, ct),
            "draft" => await db.GetDraftAsync(workspaceId, key, ct),
            _ when int.TryParse(selector, out var v) && v > 0 => await db.GetPublishedAsync(workspaceId, key, v, ct),
            _ => null,
        };
    }
}
