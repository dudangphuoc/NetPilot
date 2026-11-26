using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Files.Plugins;

/// <summary>An AIFunction with a hand-written parameter schema: JsonElement parameters otherwise become `true`, which
/// some providers (Ollama) reject.</summary>
public sealed class SchemaFunction(AIFunction inner, string schema) : DelegatingAIFunction(inner)
{
    private readonly JsonElement _schema = JsonDocument.Parse(schema).RootElement.Clone();

    public override JsonElement JsonSchema => _schema;
}
