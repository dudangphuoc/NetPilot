using Microsoft.Extensions.AI;

namespace Copilot.Harness;

/// <summary>Static tools plus per-scope sources (MCP…), matched by name or "prefix_*", and the plugins that group them;
/// a failing source only drops its own tools.</summary>
public sealed class ToolCatalog(IEnumerable<AITool> tools, IEnumerable<IToolSource> sources, IEnumerable<ToolPlugin>? plugins = null)
{
    private readonly AIFunction[] _tools = [.. tools.OfType<AIFunction>()];
    private readonly IToolSource[] _sources = [.. sources];
    private readonly ToolPlugin[] _plugins = [.. plugins ?? []];

    public ToolCatalog(IEnumerable<AITool> tools) : this(tools, [])
    {
    }

    public IReadOnlyList<AIFunction> All => _tools;

    public IReadOnlyList<ToolPlugin> Plugins => _plugins;

    public async ValueTask<IReadOnlyList<AIFunction>> AvailableAsync(ProviderScope scope, CancellationToken ct)
    {
        var all = new List<AIFunction>(_tools);
        foreach (var source in _sources) all.AddRange(await source.GetAsync(scope, ct));
        return all;
    }

    public async ValueTask<IReadOnlyList<AIFunction>> ResolveAsync(IReadOnlyList<string> patterns, ProviderScope scope, CancellationToken ct) =>
        [.. (await AvailableAsync(scope, ct)).Where(t => patterns.Any(p => Matches(p, t.Name)))];

    public static bool Matches(string pattern, string name) =>
        pattern == "*" || pattern == name || (pattern.EndsWith('*') && name.StartsWith(pattern[..^1], StringComparison.Ordinal));
}
