using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Files.Plugins;

public sealed class SchemaFunction(AIFunction inner, string schema) : DelegatingAIFunction(inner)
{
    private readonly JsonElement _schema = JsonDocument.Parse(schema).RootElement.Clone();

    public override JsonElement JsonSchema => _schema;
}
