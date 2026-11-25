using Copilot.Harness;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Tools.Mcp;

/// <summary>An MCP tool under the Copilot name `server__tool` (20/07 §1); anything not marked readOnlyHint counts as a
/// side effect, so governance asks for approval by default.</summary>
public sealed class McpToolAdapter(AIFunction inner, string name, bool sideEffect) : DelegatingAIFunction(inner)
{
    private readonly Dictionary<string, object?> _properties = new(inner.AdditionalProperties) { [ToolMetadata.SideEffectKey] = sideEffect };

    public override string Name => name;

    public override IReadOnlyDictionary<string, object?> AdditionalProperties => _properties;
}
