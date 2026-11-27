using System.Net;
using System.Text;
using System.Text.Json;

namespace Copilot.Scenarios;

/// <summary>Offline fake of openai.test / anthropic.test / typesafe.test; replies name the key used, and key
/// suffixes steer failures (revoked → 401, down → 503, ts-slow, ts-wrong, ts-long, ts-overload).</summary>
public sealed class StubProviders : HttpMessageHandler
{
    public List<(string Host, string Path, string Key, string Body)> Calls { get; } = [];

    public int CountKey(string key) { lock (Calls) return Calls.Count(c => c.Key == key); }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct);
        var key = request.Headers.Authorization?.Parameter ?? (request.Headers.TryGetValues("x-api-key", out var v) ? v.First() : "");
        lock (Calls) Calls.Add((request.RequestUri!.Host, request.RequestUri.AbsolutePath, key, body));
        if (key.EndsWith("revoked", StringComparison.Ordinal)) return Json(HttpStatusCode.Unauthorized, """{"error":{"message":"invalid key"}}""");
        if (key.EndsWith("down", StringComparison.Ordinal)) return Json(HttpStatusCode.ServiceUnavailable, "{}");
        return request.RequestUri.Host switch
        {
            "openai.test" => OpenAi(key, body),
            "anthropic.test" => Sse(AnthropicEvents),
            "typesafe.test" => await TypeSafe(request.RequestUri.AbsolutePath, key, body, ct),
            "mcp.test" => Mcp(request.Method, body),
            "github.test" => GitHub(request.RequestUri.AbsolutePath, body),
            "api.github.test" => Json(HttpStatusCode.OK, """{"login":"carol-gh"}"""),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        };
    }

    private static HttpResponseMessage OpenAi(string key, string body)
    {
        var text = "key=" + key[^4..];
        if (!body.Contains("\"stream\":true", StringComparison.Ordinal))
            return Json(HttpStatusCode.OK, $$$"""{"id":"c1","object":"chat.completion","created":1,"model":"m","choices":[{"index":0,"message":{"role":"assistant","content":"{{{text}}}"},"finish_reason":"stop"}],"usage":{"prompt_tokens":10,"completion_tokens":3,"total_tokens":13}}""");
        return Sse([
            $$"""{"id":"c1","object":"chat.completion.chunk","created":1,"model":"m","choices":[{"index":0,"delta":{"role":"assistant","content":"{{text}}"},"finish_reason":null}]}""",
            """{"id":"c1","object":"chat.completion.chunk","created":1,"model":"m","choices":[{"index":0,"delta":{},"finish_reason":"stop"}]}""",
            """{"id":"c1","object":"chat.completion.chunk","created":1,"model":"m","choices":[],"usage":{"prompt_tokens":10,"completion_tokens":3,"total_tokens":13}}""",
            "[DONE]"]);
    }

    private static readonly string[] AnthropicEvents =
    [
        """{"type":"message_start","message":{"id":"msg_1","model":"claude-test","usage":{"input_tokens":21}}}""",
        """{"type":"content_block_start","index":0,"content_block":{"type":"text","text":""}}""",
        """{"type":"content_block_delta","index":0,"delta":{"type":"text_delta","text":"Để tôi xem "}}""",
        """{"type":"content_block_delta","index":0,"delta":{"type":"text_delta","text":"thời tiết."}}""",
        """{"type":"content_block_stop","index":0}""",
        """{"type":"content_block_start","index":1,"content_block":{"type":"tool_use","id":"toolu_1","name":"get_weather","input":{}}}""",
        """{"type":"content_block_delta","index":1,"delta":{"type":"input_json_delta","partial_json":"{\"city\":"}}""",
        """{"type":"content_block_delta","index":1,"delta":{"type":"input_json_delta","partial_json":"\"Huế\"}"}}""",
        """{"type":"content_block_stop","index":1}""",
        """{"type":"message_delta","delta":{"stop_reason":"tool_use"},"usage":{"output_tokens":17}}""",
        """{"type":"message_stop"}""",
    ];

    private static async Task<HttpResponseMessage> TypeSafe(string path, string key, string body, CancellationToken ct)
    {
        if (path.EndsWith("/models", StringComparison.Ordinal))
            return Json(HttpStatusCode.OK, """{"models":[{"name":"jev-latest","description":"General-purpose system one model.","release_date":"2026-09-15"}]}""");
        switch (key)
        {
            case "ts-slow": await Task.Delay(3000, ct); break;
            case "ts-overload": return Json((HttpStatusCode)529, """{"detail":"overloaded"}""");
            case "ts-long": return Json(HttpStatusCode.BadRequest, """{"detail":"max_tokens_exceeded"}""");
        }
        using var doc = JsonDocument.Parse(body);
        var answers = new StringBuilder();
        foreach (var q in doc.RootElement.GetProperty("questions").EnumerateObject())
        {
            if (answers.Length > 0) answers.Append(',');
            var type = q.Value.GetProperty("type").GetString();
            var answer = type switch
            {
                "choice" => $$$"""{"type":"choice","choice":"{{{(key == "ts-wrong" ? "nope" : q.Value.GetProperty("criteria").EnumerateObject().Last().Name)}}}","confidence":0.9,"probabilities":{}}""",
                "score" => """{"type":"score","score":1.4,"confidence":0.6,"legend":{},"probabilities":{"0":0.2,"1":0.2,"2":0.6}}""",
                _ => """{"type":"noul","noul":0.83}""",
            };
            answers.Append(JsonSerializer.Serialize(q.Name, ScenarioJson.Default.String)).Append(':').Append(answer);
        }
        return Json(HttpStatusCode.OK, """{"model":"jev-1.14.0","answers":{""" + answers + """},"usage":{"input_tokens":42,"output_tokens":3}}""");
    }

    /// <summary>Minimal MCP Streamable HTTP server: initialize, tools/list (search is read-only, delete_page is not),
    /// tools/call; plain JSON responses, 202 for notifications, 405 for the optional GET stream.</summary>
    private static HttpResponseMessage Mcp(HttpMethod method, string body)
    {
        if (method == HttpMethod.Get) return new HttpResponseMessage(HttpStatusCode.MethodNotAllowed);
        if (method == HttpMethod.Delete) return new HttpResponseMessage(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        if (!root.TryGetProperty("id", out var id)) return new HttpResponseMessage(HttpStatusCode.Accepted);
        var p = root.TryGetProperty("params", out var pp) ? pp : default;
        var result = root.GetProperty("method").GetString() switch
        {
            "initialize" => $$$"""{"protocolVersion":"{{{p.GetProperty("protocolVersion").GetString()}}}","capabilities":{"tools":{"listChanged":false}},"serverInfo":{"name":"stub-docs","version":"1.0"}}""",
            "tools/list" => """{"tools":[{"name":"search","description":"Search the docs","inputSchema":{"type":"object","properties":{"q":{"type":"string"}},"required":["q"]},"annotations":{"readOnlyHint":true}},{"name":"delete_page","description":"Delete a page","inputSchema":{"type":"object","properties":{"id":{"type":"string"}}}}]}""",
            "tools/call" => CallTool(p),
            _ => null,
        };
        var response = Json(HttpStatusCode.OK, result is null
            ? """{"jsonrpc":"2.0","id":""" + id.GetRawText() + ""","error":{"code":-32601,"message":"Method not found"}}"""
            : """{"jsonrpc":"2.0","id":""" + id.GetRawText() + ""","result":""" + result + "}");
        response.Headers.Add("Mcp-Session-Id", "stub-session");
        return response;
    }

    private static string CallTool(JsonElement p)
    {
        var args = p.TryGetProperty("arguments", out var a) ? a : default;
        var text = p.GetProperty("name").GetString() == "search" ? "found: " + args.GetProperty("q").GetString() : "deleted: " + args.GetProperty("id").GetString();
        return """{"content":[{"type":"text","text":""" + JsonSerializer.Serialize(text, ScenarioJson.Default.String) + """}],"isError":false}""";
    }

    private static HttpResponseMessage Json(HttpStatusCode code, string json) =>
        new(code) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static HttpResponseMessage Sse(IEnumerable<string> events) =>
        new(HttpStatusCode.OK) { Content = new StringContent(string.Concat(events.Select(e => "data: " + e + "\n\n")), Encoding.UTF8, "text/event-stream") };

    /// <summary>GitHub device flow (C-36): the first poll is pending, the next one approves; tokens last 60 s so the
    /// first call refreshes them (grant refresh_token answers ghu_refreshed).</summary>
    public int GitHubPolls { get; private set; }

    private HttpResponseMessage GitHub(string path, string body)
    {
        if (path == "/login/device/code")
            return Json(HttpStatusCode.OK, """{"device_code":"dev-123","user_code":"ABCD-1234","verification_uri":"https://github.test/login/device","interval":0,"expires_in":900}""");
        if (body.Contains("grant_type=refresh_token", StringComparison.Ordinal))
            return Json(HttpStatusCode.OK, """{"access_token":"ghu_refreshed","expires_in":28800,"refresh_token":"ghr_two","refresh_token_expires_in":15897600,"token_type":"bearer"}""");
        if (!body.Contains("device_code=dev-123", StringComparison.Ordinal)) return Json(HttpStatusCode.OK, """{"error":"incorrect_device_code"}""");
        return ++GitHubPolls == 1
            ? Json(HttpStatusCode.OK, """{"error":"authorization_pending"}""")
            : Json(HttpStatusCode.OK, """{"access_token":"ghu_first","expires_in":60,"refresh_token":"ghr_one","refresh_token_expires_in":15897600,"token_type":"bearer"}""");
    }
}
