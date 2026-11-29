using Anthropic;
using Copilot.Spikes;
using Microsoft.Extensions.AI;

var plain = """{"id":"msg_1","type":"message","role":"assistant","model":"claude-test","content":[{"type":"text","text":"Xin chào từ Anthropic mock"}],"stop_reason":"end_turn","stop_sequence":null,"usage":{"input_tokens":12,"output_tokens":7}}""";
var sse = string.Concat(
    "event: message_start\ndata: {\"type\":\"message_start\",\"message\":{\"id\":\"msg_2\",\"type\":\"message\",\"role\":\"assistant\",\"model\":\"claude-test\",\"content\":[],\"stop_reason\":null,\"stop_sequence\":null,\"usage\":{\"input_tokens\":12,\"output_tokens\":1}}}\n\n",
    "event: content_block_start\ndata: {\"type\":\"content_block_start\",\"index\":0,\"content_block\":{\"type\":\"text\",\"text\":\"\"}}\n\n",
    "event: content_block_delta\ndata: {\"type\":\"content_block_delta\",\"index\":0,\"delta\":{\"type\":\"text_delta\",\"text\":\"Một, \"}}\n\n",
    "event: content_block_delta\ndata: {\"type\":\"content_block_delta\",\"index\":0,\"delta\":{\"type\":\"text_delta\",\"text\":\"hai, ba\"}}\n\n",
    "event: content_block_stop\ndata: {\"type\":\"content_block_stop\",\"index\":0}\n\n",
    "event: message_delta\ndata: {\"type\":\"message_delta\",\"delta\":{\"stop_reason\":\"end_turn\",\"stop_sequence\":null},\"usage\":{\"output_tokens\":5}}\n\n",
    "event: message_stop\ndata: {\"type\":\"message_stop\"}\n\n");

await using var mock = new MockServer(5301, (path, body) =>
    body.Contains("\"stream\":true") ? ("text/event-stream", sse) : ("application/json", plain));

IChatClient client = new AnthropicClient { ApiKey = "sk-test", BaseUrl = "http://127.0.0.1:5301" }.AsIChatClient("claude-test");
var r = await client.GetResponseAsync("Chào");
Console.WriteLine($"[plain] {r.Text} | in={r.Usage?.InputTokenCount} out={r.Usage?.OutputTokenCount}");
var text = "";
await foreach (var u in client.GetStreamingResponseAsync("Đếm")) text += u.Text;
Console.WriteLine($"[stream] {text}");
Console.WriteLine($"[requests] {mock.Requests.Count} first={mock.Requests[0][..Math.Min(120, mock.Requests[0].Length)]}");
return r.Text.Contains("Anthropic") && text == "Một, hai, ba" ? 0 : 1;
