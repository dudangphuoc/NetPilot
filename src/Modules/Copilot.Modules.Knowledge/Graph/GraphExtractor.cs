using System.Text.Json;
using Copilot.Harness;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Knowledge.Graph;

/// <summary>Asks the model (as the uploader, so BYOK applies) for entities and relations of a few chunks; Suffix
/// (Knowledge:ExtractionSuffix, default "/no_think" for qwen3) stops thinking models spending the budget.</summary>
public sealed class GraphExtractor(IChatClient chat, Microsoft.Extensions.Logging.ILogger<GraphExtractor> log, string suffix)
{
    public const string Prompt = """
        Extract the important entities and the relations between them from the text below.
        Answer ONLY with JSON: {"entities":[{"name":"...","type":"person|organization|product|place|concept|event|document|other"}],
        "relations":[{"from":"entity name","type":"short verb phrase","to":"entity name"}]}
        Keep names as written in the text (same language). At most 15 entities and 20 relations.

        TEXT:
        """;

    public async Task<(List<GraphEntity> Entities, List<(string From, string Type, string To)> Relations)> ExtractAsync(string text, ProviderScope scope,
        CancellationToken ct)
    {
        var options = scope.ApplyTo(new ChatOptions { Temperature = 0, MaxOutputTokens = 4000, AdditionalProperties = new() { ["reasoning_effort"] = "none" } });
        var response = await chat.GetResponseAsync([new ChatMessage(ChatRole.User, Prompt + text + (suffix.Length > 0 ? "\n" + suffix : ""))], options, ct);
        var parsed = Parse(response.Text);
        if (parsed.Item1.Count == 0)
            Microsoft.Extensions.Logging.LoggerExtensions.LogWarning(log, "graph extraction found nothing; answer starts: {Answer}",
                response.Text.Length > 400 ? response.Text[..400] : response.Text);
        return parsed;
    }

    public static (List<GraphEntity>, List<(string, string, string)>) Parse(string answer)
    {
        var start = answer.IndexOf('{');
        var end = answer.LastIndexOf('}');
        if (start < 0 || end <= start) return ([], []);
        try
        {
            using var doc = JsonDocument.Parse(answer[start..(end + 1)]);
            var entities = Items(doc.RootElement, "entities").Select(e => (Name: Str(e, "name"), Type: Str(e, "type")))
                .Where(e => e.Name.Length is > 0 and <= 120).Select(e => new GraphEntity(GraphStore.KeyOf(e.Name), e.Name.Trim(), e.Type.Length > 0 ? e.Type : "other"))
                .DistinctBy(e => e.Key).ToList();
            var relations = Items(doc.RootElement, "relations").Select(r => (GraphStore.KeyOf(Str(r, "from")), Str(r, "type").Trim(), GraphStore.KeyOf(Str(r, "to"))))
                .Where(r => r.Item1.Length > 0 && r.Item3.Length > 0 && r.Item2.Length is > 0 and <= 60).ToList();
            return (entities, relations);
        }
        catch (JsonException) { return ([], []); }
    }

    private static IEnumerable<JsonElement> Items(JsonElement root, string name) =>
        root.TryGetProperty(name, out var a) && a.ValueKind == JsonValueKind.Array ? a.EnumerateArray() : [];

    private static string Str(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
}
