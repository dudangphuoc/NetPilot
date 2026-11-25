using Microsoft.Extensions.AI;

namespace Copilot.Harness;

/// <summary>All tools registered as AITool; resolves an agent's tool list by exact name or "prefix_*" glob.</summary>
public sealed class ToolCatalog(IEnumerable<AITool> tools)
{
    private readonly AIFunction[] _tools = [.. tools.OfType<AIFunction>()];

    public IReadOnlyList<AIFunction> All => _tools;

    public IEnumerable<AIFunction> Resolve(IReadOnlyList<string> patterns) =>
        _tools.Where(t => patterns.Any(p => Matches(p, t.Name)));

    private static bool Matches(string pattern, string name) =>
        pattern == "*" || pattern == name || (pattern.EndsWith('*') && name.StartsWith(pattern[..^1], StringComparison.Ordinal));
}
