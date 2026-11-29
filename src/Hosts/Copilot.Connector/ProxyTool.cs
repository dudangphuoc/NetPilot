using System.Text;
using System.Text.Json;
using Copilot.Contracts.Connector.V1;
using Microsoft.Extensions.AI;

namespace Copilot.Connector;

public sealed class ProxyTool(ToolDeclaration declaration, LiveTurn turn) : AIFunction
{
    private readonly JsonElement _schema = Schema(declaration.ParametersJson);

    public override string Name => declaration.Name;

    public override string Description => declaration.Description;

    public override JsonElement JsonSchema => _schema;

    protected override async ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
    {
        var result = await turn.CallAsync(Name, ArgumentsJson(arguments), cancellationToken);
        using var doc = JsonDocument.Parse(result);
        return doc.RootElement.Clone();
    }

    private static JsonElement Schema(string json)
    {
        using var doc = JsonDocument.Parse(json.Length > 0 ? json : """{"type":"object","properties":{}}""");
        return doc.RootElement.Clone();
    }

    public static string ArgumentsJson(IEnumerable<KeyValuePair<string, object?>> arguments)
    {
        using var buffer = new MemoryStream();
        using (var w = new Utf8JsonWriter(buffer))
        {
            w.WriteStartObject();
            foreach (var (key, value) in arguments)
            {
                w.WritePropertyName(key);
                switch (value)
                {
                    case null: w.WriteNullValue(); break;
                    case JsonElement e: e.WriteTo(w); break;
                    case string s: w.WriteStringValue(s); break;
                    case bool b: w.WriteBooleanValue(b); break;
                    case int i: w.WriteNumberValue(i); break;
                    case long l: w.WriteNumberValue(l); break;
                    case double d: w.WriteNumberValue(d); break;
                    default: w.WriteStringValue(value.ToString()); break;
                }
            }
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.ToArray());
    }
}
