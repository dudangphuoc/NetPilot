using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Copilot.Modules.Knowledge.Ingestion;

/// <summary>Embeddings through an OpenAI-compatible /embeddings endpoint (bge-m3 on the infra GPU, 1024 dims):
/// Knowledge:EmbeddingEndpoint, Knowledge:EmbeddingModel.</summary>
public sealed class EmbeddingClient(HttpClient http, string endpoint, string model)
{
    public const int Dimensions = 1024;

    public string Model => model;

    public async Task<List<float[]>> EmbedAsync(IReadOnlyList<string> inputs, CancellationToken ct)
    {
        var result = new List<float[]>();
        foreach (var batch in inputs.Chunk(16))
        {
            var body = new JsonObject { ["model"] = model, ["input"] = new JsonArray([.. batch.Select(s => (JsonNode?)s)]) };
            using var content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
            using var response = await http.PostAsync(endpoint.TrimEnd('/') + "/embeddings", content, ct);
            var text = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"embedding {(int)response.StatusCode}: {(text.Length > 200 ? text[..200] : text)}");
            using var doc = JsonDocument.Parse(text);
            foreach (var item in doc.RootElement.GetProperty("data").EnumerateArray().OrderBy(d => d.GetProperty("index").GetInt32()))
                result.Add([.. item.GetProperty("embedding").EnumerateArray().Select(v => v.GetSingle())]);
        }
        return result;
    }

    public static string ToVector(float[] v)
    {
        if (v.Length != Dimensions) throw new InvalidOperationException($"embedding has {v.Length} dims, expected {Dimensions}");
        return "[" + string.Join(',', v.Select(x => x.ToString("R", CultureInfo.InvariantCulture))) + "]";
    }

    public static float[] FromVector(string text) =>
        [.. text.Trim('[', ']').Split(',', StringSplitOptions.RemoveEmptyEntries).Select(s => float.Parse(s, CultureInfo.InvariantCulture))];
}
