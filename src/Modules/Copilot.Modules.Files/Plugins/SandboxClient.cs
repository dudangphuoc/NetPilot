using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Modules.Files.Persistence;
using Copilot.Modules.Files.Storage;

namespace Copilot.Modules.Files.Plugins;

/// <summary>HTTP client of the file sandbox on the infra host (C-28): fixed operations, files in and out as base64; the
/// output files are saved for the user and returned as links.</summary>
public sealed class SandboxClient(HttpClient http, Uri baseUrl, FileStore store)
{
    public static JsonObject FileNode(FileContentRow f) =>
        new() { ["name"] = f.Name, ["media_type"] = f.MediaType, ["content"] = Convert.ToBase64String(f.Content) };

    public async Task<JsonElement> RunAsync(string op, JsonObject body, Guid userId, Guid? workspaceId, CancellationToken ct)
    {
        using var content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
        using var response = await http.PostAsync(new Uri(baseUrl, "ops/" + op), content, ct);
        var text = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode) return Error($"sandbox {op}: {(int)response.StatusCode} {Trim(text)}");
        using var doc = JsonDocument.Parse(text);
        var result = new JsonObject();
        if (doc.RootElement.TryGetProperty("text", out var t) && t.GetString() is { Length: > 0 } s) result["text"] = s;
        if (doc.RootElement.TryGetProperty("data", out var d)) result["data"] = JsonNode.Parse(d.GetRawText());
        var saved = new JsonArray();
        foreach (var f in doc.RootElement.GetProperty("files").EnumerateArray())
        {
            var file = await store.SaveAsync(userId, workspaceId, f.GetProperty("name").GetString()!, f.GetProperty("media_type").GetString() ?? "",
                Convert.FromBase64String(f.GetProperty("content").GetString()!), "generated", ct);
            saved.Add((JsonNode?)new JsonObject { ["file_id"] = file.Id.ToString(), ["name"] = file.Name, ["url"] = file.Url, ["size_bytes"] = file.SizeBytes });
        }
        if (saved.Count > 0) result["files"] = saved;
        return JsonDocument.Parse(result.ToJsonString()).RootElement.Clone();
    }

    public static JsonElement Error(string message) =>
        JsonDocument.Parse(new JsonObject { ["error"] = message }.ToJsonString()).RootElement.Clone();

    private static string Trim(string s) => s.Length > 400 ? s[..400] : s;
}
