using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.Reports.Rendering;

public sealed class ReportSandbox(HttpClient http, Uri baseUrl)
{
    public async Task<IReadOnlyList<SplitSection>> SplitAsync(string fileName, byte[] content, CancellationToken ct)
    {
        var body = new JsonObject { ["file"] = new JsonObject { ["name"] = fileName, ["content"] = Convert.ToBase64String(content) } };
        using var doc = await PostAsync("template_split", body, ct);
        var sections = new List<SplitSection>();
        foreach (var s in doc.RootElement.GetProperty("data").GetProperty("sections").EnumerateArray())
            sections.Add(new SplitSection(Text(s, "key"), Text(s, "kind"), Text(s, "title"), Text(s, "html")));
        return sections;
    }

    public async Task<RenderedPdf> RenderPdfAsync(string title, string html, string css, CancellationToken ct)
    {
        using var doc = await PostAsync("pdf_render", new JsonObject { ["title"] = title, ["html"] = html, ["css"] = css }, ct);
        var file = doc.RootElement.GetProperty("files").EnumerateArray().FirstOrDefault();
        if (file.ValueKind != JsonValueKind.Object) throw new UnavailableException("TASKS_REPORTS_SANDBOX_FAILED", "The sandbox returned no PDF");
        return new RenderedPdf(Text(file, "name"), Convert.FromBase64String(Text(file, "content")));
    }

    private async Task<JsonDocument> PostAsync(string op, JsonObject body, CancellationToken ct)
    {
        using var content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
        HttpResponseMessage response;
        try
        {
            response = await http.PostAsync(new Uri(baseUrl, "ops/" + op), content, ct);
        }
        catch (Exception e) when (e is HttpRequestException || (e is TaskCanceledException && !ct.IsCancellationRequested))
        {
            throw new UnavailableException("TASKS_REPORTS_SANDBOX_UNAVAILABLE", $"The file sandbox is not reachable ({op})");
        }
        using (response)
        {
            var text = await response.Content.ReadAsStringAsync(ct);
            if (response.IsSuccessStatusCode) return JsonDocument.Parse(text);
            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge or HttpStatusCode.UnprocessableEntity)
                throw new ValidationException(new Dictionary<string, string> { [op] = Detail(text) });
            throw new UnavailableException("TASKS_REPORTS_SANDBOX_FAILED", $"sandbox {op}: {(int)response.StatusCode}");
        }
    }

    private static string Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    private static string Detail(string text)
    {
        var raw = text.Length > 400 ? text[..400] : text;
        if (!text.StartsWith('{')) return raw;
        try
        {
            using var doc = JsonDocument.Parse(text);
            return doc.RootElement.TryGetProperty("detail", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() ?? raw : raw;
        }
        catch (JsonException)
        {
            return raw;
        }
    }
}
