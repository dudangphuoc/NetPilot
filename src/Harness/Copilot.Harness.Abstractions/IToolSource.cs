using Microsoft.Extensions.AI;

namespace Copilot.Harness;

/// <summary>Tools that depend on who runs (e.g. a workspace's MCP servers); merged with the static tools by
/// ToolCatalog.</summary>
public interface IToolSource
{
    ValueTask<IReadOnlyList<AIFunction>> GetAsync(ProviderScope scope, CancellationToken ct);
}
