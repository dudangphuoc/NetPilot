using System.Text.Json;
using Anthropic;
using Copilot.Spikes;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Tools.Shell;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

// S15: MAF 1.28 components in a Native AOT binary — each check prints PASS/FAIL with a detail line.
var results = new List<(string Name, bool Ok, string Detail)>();
async Task Check(string name, Func<Task<string>> body)
{
    try { var d = await body(); results.Add((name, true, d)); }
    catch (Exception e) { results.Add((name, false, $"{e.GetType().Name}: {e.Message.Split('\n')[0]}")); }
}
FunctionCallContent Call(string id, string city) => new(id, "get_weather", new Dictionary<string, object?> { ["city"] = city });

await Check("core: ChatClientAgent + tool + streaming", async () =>
{
    var agent = new FakeChat(Call("c1", "Huế"), "Huế 31°C").AsAIAgent(instructions: "Trợ lý thời tiết", tools: [new WeatherTool()]);
    var text = "";
    await foreach (var u in agent.RunStreamingAsync("Thời tiết Huế?")) text += u.Text;
    return WeatherTool.Calls == 1 && text.Contains("31") ? $"tool calls={WeatherTool.Calls}, text='{text}'" : throw new Exception($"calls={WeatherTool.Calls} text='{text}'");
});

await Check("core: SerializeSessionAsync / Deserialize (default options)", async () =>
{
    var agent = new FakeChat("một", "hai").AsAIAgent(instructions: "x");
    var session = await agent.CreateSessionAsync();
    await agent.RunAsync("câu 1", session);
    var json = await agent.SerializeSessionAsync(session);
    var restored = await agent.DeserializeSessionAsync(json);
    var r = await agent.RunAsync("câu 2", restored);
    return $"session {json.GetRawText().Length} bytes, after restore '{r.Text}'";
});

await Check("core: session serialize after message-list input + tool call (MafLoop case)", async () =>
{
    var agent = new FakeChat(Call("c9", "Huế"), "xong").AsAIAgent(instructions: "x", tools: [new WeatherTool()]);
    var session = await agent.CreateSessionAsync();
    await agent.RunAsync(new List<ChatMessage> { new(ChatRole.User, "Huế?"), new(ChatRole.Assistant, "để xem"), new(ChatRole.User, "nhanh") }, session);
    var json = await agent.SerializeSessionAsync(session);
    return $"session {json.GetRawText().Length} bytes";
});

await Check("core: ApprovalRequiredAIFunction → ToolApprovalRequestContent → approve", async () =>
{
    var before = WeatherTool.Calls;
    var agent = new FakeChat(Call("c2", "Vinh"), "Vinh nắng").AsAIAgent(instructions: "x", tools: [new ApprovalRequiredAIFunction(new WeatherTool())]);
    var session = await agent.CreateSessionAsync();
    var first = await agent.RunAsync("Vinh?", session);
    var request = first.Messages.SelectMany(m => m.Contents).OfType<ToolApprovalRequestContent>().Single();
    var second = await agent.RunAsync(new ChatMessage(ChatRole.User, [request.CreateResponse(true)]), session);
    if (WeatherTool.Calls != before + 1) throw new Exception("tool did not run");
    var json = await agent.SerializeSessionAsync(session);
    return $"request {request.RequestId}, tool ran after approval, '{second.Text}', session after approval {json.GetRawText().Length} bytes";
});

await Check("harness: HarnessAgent (AsHarnessAgent)", async () =>
{
    var agent = new FakeChat("chào từ harness").AsHarnessAgent(new HarnessAgentOptions { Name = "h", DisableCompaction = true });
    var r = await agent.RunAsync("chào");
    return $"{agent.GetType().Name}: '{r.Text}'";
});

await Check("workflows: sequential agents in-process", async () =>
{
    var a = new FakeChat("bản nháp").AsAIAgent(name: "writer", instructions: "viết");
    var b = new FakeChat("bản đã sửa").AsAIAgent(name: "editor", instructions: "sửa");
    var workflow = AgentWorkflowBuilder.BuildSequential(a, b);
    await using var run = await InProcessExecution.RunStreamingAsync(workflow, new List<ChatMessage> { new(ChatRole.User, "viết câu chào") });
    await run.TrySendMessageAsync(new TurnToken(emitEvents: true));
    var outputs = 0;
    var events = 0;
    await foreach (var e in run.WatchStreamAsync())
    {
        events++;
        if (e is WorkflowOutputEvent) { outputs++; break; }
    }
    return outputs == 1 ? $"{events} events, output reached" : throw new Exception($"no output after {events} events");
});

await Check("declarative: agent from YAML (ChatClientPromptAgentFactory)", async () =>
{
    var factory = new ChatClientPromptAgentFactory(new FakeChat("từ YAML"));
    var agent = await factory.CreateFromYamlAsync("""
        kind: Prompt
        name: yaml-agent
        instructions: Bạn là agent khai báo bằng YAML.
        """);
    var r = await agent.RunAsync("chào");
    return $"{agent.Name}: '{r.Text}'";
});

await Check("anthropic: AnthropicClient.AsAIAgent (mock HTTP)", async () =>
{
    await using var mock = new MockServer(5315, (_, body) => body.Contains("\"stream\":true")
        ? ("text/event-stream", "event: message_start\ndata: {\"type\":\"message_start\",\"message\":{\"id\":\"m\",\"type\":\"message\",\"role\":\"assistant\",\"model\":\"c\",\"content\":[],\"stop_reason\":null,\"stop_sequence\":null,\"usage\":{\"input_tokens\":1,\"output_tokens\":1}}}\n\nevent: content_block_start\ndata: {\"type\":\"content_block_start\",\"index\":0,\"content_block\":{\"type\":\"text\",\"text\":\"\"}}\n\nevent: content_block_delta\ndata: {\"type\":\"content_block_delta\",\"index\":0,\"delta\":{\"type\":\"text_delta\",\"text\":\"Xin chào\"}}\n\nevent: content_block_stop\ndata: {\"type\":\"content_block_stop\",\"index\":0}\n\nevent: message_delta\ndata: {\"type\":\"message_delta\",\"delta\":{\"stop_reason\":\"end_turn\",\"stop_sequence\":null},\"usage\":{\"output_tokens\":2}}\n\nevent: message_stop\ndata: {\"type\":\"message_stop\"}\n\n")
        : ("application/json", """{"id":"m","type":"message","role":"assistant","model":"c","content":[{"type":"text","text":"Xin chào"}],"stop_reason":"end_turn","stop_sequence":null,"usage":{"input_tokens":1,"output_tokens":2}}"""));
    var agent = new AnthropicClient { ApiKey = "sk-test", BaseUrl = "http://127.0.0.1:5315" }.AsAIAgent(model: "claude-test", instructions: "x");
    var r = await agent.RunAsync("chào");
    return $"'{r.Text}'";
});

await Check("a2a: A2AClient.AsAIAgent (construct only)", () =>
{
    var agent = new Microsoft.Agents.AI.A2A.A2AAgent(new A2A.A2AClient(new Uri("http://127.0.0.1:5399/a2a")));
    return Task.FromResult(agent.GetType().Name);
});

await Check("tools.shell: LocalShellExecutor + AsAIFunction (approval-gated)", async () =>
{
    var shell = new LocalShellExecutor();
    var result = await shell.RunAsync("echo copilot-s15");
    var fn = shell.AsAIFunction();
    return $"{result}".Contains("copilot-s15") ? $"echo ok, function {fn.Name} is {fn.GetType().Name}" : throw new Exception($"{result}");
});

await Check("mcp: Microsoft.Agents.AI.Mcp types load", () => Task.FromResult(typeof(Microsoft.Agents.AI.Mcp.McpClientTaskExtensions).FullName + ", " + typeof(Microsoft.Agents.AI.AgentSkillsProviderBuilderMcpExtensions).Name));

foreach (var r in results) Console.WriteLine($"{(r.Ok ? "PASS" : "FAIL")} {r.Name} — {r.Detail}");
return results.All(r => r.Ok) ? 0 : 1;
