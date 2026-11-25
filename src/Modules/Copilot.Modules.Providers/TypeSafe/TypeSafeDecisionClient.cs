using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Harness;
using Copilot.Modules.Providers.Runtime;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Providers.TypeSafe;

/// <summary>TypeSafe System One client (POST /v1/systemone, docs.typesafe.ai 2026-11-25); a choice outside the
/// criteria is a bad response (04 §11.1).</summary>
public sealed class TypeSafeDecisionClient(HttpClient http, string endpoint, string apiKey, string model) : IDecisionClient
{
    private readonly string _root = endpoint.TrimEnd('/').EndsWith("/v1", StringComparison.Ordinal) ? endpoint.TrimEnd('/') : endpoint.TrimEnd('/') + "/v1";

    public async ValueTask<DecisionResult> DecideAsync(DecisionRequest request, CancellationToken ct)
    {
        using var message = Post("/systemone", Body(request).ToJsonString());
        using var response = await http.SendAsync(message, ct);
        if (!ProviderErrors.IsSuccess(response.StatusCode)) throw await ProviderErrors.FromResponseAsync(response, ct);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return Parse(doc.RootElement, request);
    }

    /// <summary>GET /v1/models — the cheapest call that proves the key works (TestConnection).</summary>
    public async Task<IReadOnlyList<string>> ListModelsAsync(CancellationToken ct)
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, _root + "/models");
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        using var response = await http.SendAsync(message, ct);
        if (!ProviderErrors.IsSuccess(response.StatusCode)) throw await ProviderErrors.FromResponseAsync(response, ct);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return [.. doc.RootElement.GetProperty("models").EnumerateArray().Select(m => m.GetProperty("name").GetString() ?? "")];
    }

    private HttpRequestMessage Post(string path, string json)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, _root + path) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        return message;
    }

    private JsonObject Body(DecisionRequest request)
    {
        var questions = new JsonObject();
        foreach (var q in request.Questions)
        {
            var node = new JsonObject { ["type"] = Kind(q.Kind), ["instructions"] = q.Instructions };
            if (Criteria(q) is { } criteria) node["criteria"] = criteria;
            questions[q.Id] = node;
        }
        return new JsonObject { ["model"] = request.Model ?? model, ["state"] = request.State, ["questions"] = questions };
    }

    private static JsonNode? Criteria(DecisionQuestion q) => q.Kind switch
    {
        DecisionKind.Choice => new JsonObject(q.Options.Select(o => KeyValuePair.Create(o.Key, (JsonNode?)o.Description))),
        DecisionKind.Score => new JsonArray([.. q.Options.Select(o => (JsonNode?)(o.Description ?? o.Key))]),
        _ when q.Options.Count > 0 => new JsonObject(q.Options.Select(o => KeyValuePair.Create(o.Key, (JsonNode?)o.Description))),
        _ => null,
    };

    private static string Kind(DecisionKind kind) => kind switch { DecisionKind.Choice => "choice", DecisionKind.Score => "score", _ => "noul" };

    private DecisionResult Parse(JsonElement root, DecisionRequest request)
    {
        var answers = new Dictionary<string, DecisionAnswer>();
        if (!root.TryGetProperty("answers", out var all)) throw Bad("missing answers");
        foreach (var q in request.Questions)
        {
            if (!all.TryGetProperty(q.Id, out var a)) throw Bad($"missing answer '{q.Id}'");
            answers[q.Id] = q.Kind switch
            {
                DecisionKind.Choice => Choice(q, a),
                DecisionKind.Score => new DecisionAnswer(DecisionKind.Score, Score: Number(a, "score"), Confidence: Optional(a, "confidence"), Probabilities: Probabilities(a)),
                _ => new DecisionAnswer(DecisionKind.Noul, Value: Number(a, "noul")),
            };
        }
        var usage = root.TryGetProperty("usage", out var u)
            ? new UsageDetails { InputTokenCount = u.GetProperty("input_tokens").GetInt64(), OutputTokenCount = u.GetProperty("output_tokens").GetInt64() }
            : null;
        var answeredBy = root.TryGetProperty("model", out var m) ? m.GetString() : model;
        return new DecisionResult(answers, "model:" + answeredBy, usage);
    }

    private static DecisionAnswer Choice(DecisionQuestion q, JsonElement a)
    {
        var choice = a.TryGetProperty("choice", out var c) ? c.GetString() : null;
        if (choice is null || q.Options.All(o => o.Key != choice)) throw Bad($"choice '{choice}' is not one of the options of '{q.Id}'");
        return new DecisionAnswer(DecisionKind.Choice, Choice: choice, Confidence: Optional(a, "confidence"), Probabilities: Probabilities(a));
    }

    private static double Number(JsonElement a, string name) =>
        a.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : throw Bad($"missing {name}");

    private static double? Optional(JsonElement a, string name) =>
        a.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;

    private static Dictionary<string, double>? Probabilities(JsonElement a) =>
        a.TryGetProperty("probabilities", out var p) && p.ValueKind == JsonValueKind.Object
            ? p.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetDouble())
            : null;

    private static ProviderException Bad(string why) => new(ProviderCodes.BadResponse, "TypeSafe: " + why);
}
