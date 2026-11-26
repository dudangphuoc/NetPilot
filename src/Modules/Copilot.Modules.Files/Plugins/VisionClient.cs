using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Modules.Files.Persistence;

namespace Copilot.Modules.Files.Plugins;

/// <summary>Image understanding through an OpenAI-compatible vision model (qwen2.5vl on the infra GPU first, a cloud
/// model later by configuration): Vision:Endpoint, Vision:Model, Vision:ApiKey.</summary>
public sealed class VisionClient(HttpClient http, string endpoint, string model, string apiKey)
{
    public string Model => model;

    public async Task<string> AskAsync(FileContentRow image, string prompt, CancellationToken ct)
    {
        var body = new JsonObject
        {
            ["model"] = model,
            ["temperature"] = 0,
            ["messages"] = new JsonArray(new JsonObject
            {
                ["role"] = "user",
                ["content"] = new JsonArray(
                    new JsonObject { ["type"] = "text", ["text"] = prompt },
                    new JsonObject { ["type"] = "image_url", ["image_url"] = new JsonObject { ["url"] = $"data:{image.MediaType};base64,{Convert.ToBase64String(image.Content)}" } }),
            }),
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint.TrimEnd('/') + "/chat/completions")
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        using var response = await http.SendAsync(request, ct);
        var text = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"vision model {(int)response.StatusCode}: {(text.Length > 300 ? text[..300] : text)}");
        using var doc = JsonDocument.Parse(text);
        return doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";
    }
}
