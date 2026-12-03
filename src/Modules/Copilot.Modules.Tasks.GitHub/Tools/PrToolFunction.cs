using System.Text.Json;
using Copilot.Harness;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Tasks.GitHub.Tools;

public sealed class PrToolFunction(AIFunction inner, string schema, bool sideEffect) : DelegatingAIFunction(inner)
{
    private readonly JsonElement _schema = JsonDocument.Parse(schema).RootElement.Clone();
    private readonly Dictionary<string, object?> _properties = new(inner.AdditionalProperties) { [ToolMetadata.SideEffectKey] = sideEffect };

    public override JsonElement JsonSchema => _schema;

    public override IReadOnlyDictionary<string, object?> AdditionalProperties => _properties;
}
