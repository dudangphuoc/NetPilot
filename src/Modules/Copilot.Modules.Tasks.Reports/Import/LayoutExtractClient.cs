using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Reports.Layouts;

namespace Copilot.Modules.Tasks.Reports.Import;

public sealed class LayoutExtractClient(HttpClient http, Uri baseUrl)
{
    public async Task<LayoutExtract> ExtractAsync(string fileName, byte[] content, CancellationToken ct)
    {
        var body = new JsonObject { ["file"] = new JsonObject { ["name"] = fileName, ["content"] = Convert.ToBase64String(content) } };
        using var request = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
        HttpResponseMessage response;
        try
        {
            response = await http.PostAsync(new Uri(baseUrl, "ops/layout_extract"), request, ct);
        }
        catch (Exception e) when (e is HttpRequestException || (e is TaskCanceledException && !ct.IsCancellationRequested))
        {
            throw new UnavailableException("TASKS_REPORTS_SANDBOX_UNAVAILABLE", "The file sandbox is not reachable (layout_extract)");
        }
        using (response)
        {
            var text = await response.Content.ReadAsStringAsync(ct);
            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge or HttpStatusCode.UnprocessableEntity)
                throw LayoutRules.Invalid("file_id", Detail(text));
            if (!response.IsSuccessStatusCode) throw new UnavailableException("TASKS_REPORTS_SANDBOX_FAILED", $"sandbox layout_extract: {(int)response.StatusCode}");
            return Parse(JsonNode.Parse(text));
        }
    }

    private static LayoutExtract Parse(JsonNode? root)
    {
        var blocks = root?["data"]?["blocks"]?.DeepClone() as JsonArray ?? [];
        List<LayoutExtractFile> files = [.. (root?["files"] as JsonArray ?? []).OfType<JsonObject>()
            .Select(f => new LayoutExtractFile(Text(f, "name"), Text(f, "media_type"), Convert.FromBase64String(Text(f, "content"))))];
        return new LayoutExtract(blocks, files);
    }

    private static string Text(JsonObject o, string name) => o[name] is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";

    private static string Detail(string text)
    {
        try
        {
            return JsonNode.Parse(text)?["detail"] is JsonValue v && v.TryGetValue<string>(out var d) ? d : Cut(text);
        }
        catch (JsonException)
        {
            return Cut(text);
        }
    }

    private static string Cut(string text) => text.Length > 400 ? text[..400] : text;
}
