using Copilot.Spikes;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

// S15b: same session test as S15 on the repo's MAF version (1.19).
var agent = new FakeChat(new FunctionCallContent("c9", "get_weather", new Dictionary<string, object?> { ["city"] = "Huế" }), "xong")
    .AsAIAgent(instructions: "x", tools: [new WeatherTool()]);
var session = await agent.CreateSessionAsync();
await agent.RunAsync(new List<ChatMessage> { new(ChatRole.User, "Huế?"), new(ChatRole.Assistant, "để xem"), new(ChatRole.User, "nhanh") }, session);
var gated = new FakeChat(new FunctionCallContent("c2", "get_weather", new Dictionary<string, object?> { ["city"] = "Vinh" }), "Vinh nắng")
    .AsAIAgent(instructions: "x", tools: [new ApprovalRequiredAIFunction(new WeatherTool())]);
var gs = await gated.CreateSessionAsync();
var first = await gated.RunAsync("Vinh?", gs);
var req = first.Messages.SelectMany(m => m.Contents).OfType<ToolApprovalRequestContent>().Single();
await gated.RunAsync(new ChatMessage(ChatRole.User, [req.CreateResponse(true)]), gs);
try { Console.WriteLine($"PASS 1.19 session after approval — {(await gated.SerializeSessionAsync(gs)).GetRawText().Length} bytes"); }
catch (Exception e) { Console.WriteLine($"FAIL 1.19 session after approval — {e.GetType().Name}: {e.Message[..Math.Min(200, e.Message.Length)]}"); }
try
{
    var json = await agent.SerializeSessionAsync(session);
    Console.WriteLine($"PASS 1.19 session serialize — {json.GetRawText().Length} bytes");
    return 0;
}
catch (Exception e)
{
    Console.WriteLine($"FAIL 1.19 session serialize — {e.GetType().Name}: {e.Message.Split('\n')[0][..Math.Min(160, e.Message.Length)]}");
    return 1;
}
