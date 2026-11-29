using Copilot.Harness;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Tools.Mcp;

public sealed class McpToolAdapter(AIFunction inner, string name, bool sideEffect) : DelegatingAIFunction(inner)
{
    private readonly Dictionary<string, object?> _properties = new(inner.AdditionalProperties) { [ToolMetadata.SideEffectKey] = sideEffect };

    public override string Name => name;

    public override IReadOnlyDictionary<string, object?> AdditionalProperties => _properties;
}
