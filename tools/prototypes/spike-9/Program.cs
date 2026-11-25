using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using YamlDotNet.RepresentationModel;

// S9: read YAML (agent manifest / policy) with YamlDotNet's node model only (no reflection), map to JsonNode, then STJ source-gen.
var path = args.Length > 0 ? args[0] : throw new ArgumentException("yaml path");
var stream = new YamlStream();
using (var reader = new StreamReader(path)) stream.Load(reader);
var json = ToJson(stream.Documents[0].RootNode);
var policy = json.Deserialize(S9Json.Default.Policy)!;
Console.WriteLine($"[policy] {policy.Name} default={policy.DefaultAction} rules={policy.Rules.Length}");
foreach (var r in policy.Rules.Take(3)) Console.WriteLine($"  {r.Priority} {r.Name}: {r.Condition} -> {r.Action}");
return policy.Rules.Length > 0 ? 0 : 1;

static JsonNode? ToJson(YamlNode node) => node switch
{
    YamlMappingNode m => new JsonObject(m.Children.Select(kv => KeyValuePair.Create(((YamlScalarNode)kv.Key).Value!, ToJson(kv.Value)))),
    YamlSequenceNode s => new JsonArray([.. s.Children.Select(ToJson)]),
    YamlScalarNode v when v.Style is YamlDotNet.Core.ScalarStyle.Plain && long.TryParse(v.Value, out var n) => JsonValue.Create(n),
    YamlScalarNode v when v.Style is YamlDotNet.Core.ScalarStyle.Plain && bool.TryParse(v.Value, out var b) => JsonValue.Create(b),
    YamlScalarNode v => JsonValue.Create(v.Value),
    _ => null,
};

record Rule(string Name, string Condition, string Action, int Priority, string? Description);

record Policy(string Name, [property: JsonPropertyName("default_action")] string DefaultAction, Rule[] Rules);

[JsonSerializable(typeof(Policy))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
partial class S9Json : JsonSerializerContext;
