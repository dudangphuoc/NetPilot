using Copilot.Spikes;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

FunctionCallContent Call() => new("c1", "get_weather", new Dictionary<string, object?> { ["city"] = "Huế" });

// A: FICC alone, full history + response.
{
    var chat = new FakeChat(Call(), "Huế nắng").AsBuilder().UseFunctionInvocation().Build();
    var options = new ChatOptions { Tools = [new ApprovalRequiredAIFunction(new WeatherTool())] };
    var history = new List<ChatMessage> { new(ChatRole.User, "Huế?") };
    var first = await chat.GetResponseAsync(history, options);
    history.AddRange(first.Messages);
    var req = first.Messages.SelectMany(m => m.Contents).OfType<ToolApprovalRequestContent>().Single();
    try { var r = await chat.GetResponseAsync([.. history, new ChatMessage(ChatRole.User, [req.CreateResponse(true)])], options); Console.WriteLine($"PASS A ficc-only: '{r.Text}'"); }
    catch (Exception e) { Console.WriteLine($"FAIL A ficc-only: {e.Message[..Math.Min(160, e.Message.Length)]}"); }
}

// B: MAF agent, same session (known good in S15) but response sent as the only input.
{
    var agent = new FakeChat(Call(), "Huế nắng").AsAIAgent(instructions: "x", tools: [new ApprovalRequiredAIFunction(new WeatherTool())]);
    var s = await agent.CreateSessionAsync();
    var first = await agent.RunAsync(new List<ChatMessage> { new(ChatRole.User, "Huế?") }, s);
    var req = first.Messages.SelectMany(m => m.Contents).OfType<ToolApprovalRequestContent>().Single();
    try { var r = await agent.RunAsync(new ChatMessage(ChatRole.User, [req.CreateResponse(true)]), s); Console.WriteLine($"PASS B same-session: '{r.Text}'"); }
    catch (Exception e) { Console.WriteLine($"FAIL B same-session: {e.Message[..Math.Min(160, e.Message.Length)]}"); }
}

// C: MAF agent, fresh session, full history but the request's message AND the response in one list where response
// carries the request's own ToolCall object (CreateResponse) — same as MafLoop.
{
    var fake = new FakeChat(Call(), "Huế nắng");
    var agent = fake.AsAIAgent(instructions: "x", tools: [new ApprovalRequiredAIFunction(new WeatherTool())]);
    var history = new List<ChatMessage> { new(ChatRole.User, "Huế?") };
    var first = await agent.RunAsync(history, await agent.CreateSessionAsync());
    history.AddRange(first.Messages);
    var req = first.Messages.SelectMany(m => m.Contents).OfType<ToolApprovalRequestContent>().Single();
    try { var r = await agent.RunAsync([.. history, new ChatMessage(ChatRole.User, [req.CreateResponse(true)])], await agent.CreateSessionAsync()); Console.WriteLine($"PASS C fresh-session: '{r.Text}'"); }
    catch (Exception e)
    {
        Console.WriteLine($"FAIL C fresh-session: {e.Message[..Math.Min(120, e.Message.Length)]}");
        Console.WriteLine("  model saw on call 1: " + string.Join(" | ", fake.Seen[0].Select(m => m.Role + ":" + string.Join(",", m.Contents.Select(c => c.GetType().Name)))));
    }
}

// D: fresh session, history loaded into the session's InMemoryChatHistoryProvider, only the new messages as input.
{
    var fake = new FakeChat(Call(), "Huế nắng");
    var agent = fake.AsAIAgent(instructions: "x", tools: [new ApprovalRequiredAIFunction(new WeatherTool())]);
    var history = new List<ChatMessage> { new(ChatRole.User, "Huế?") };
    var s1 = await agent.CreateSessionAsync();
    var first = await agent.RunAsync(history, s1);
    var provider = agent.GetService<InMemoryChatHistoryProvider>();
    var stored = provider?.GetMessages(s1) ?? [];
    var req = first.Messages.SelectMany(m => m.Contents).OfType<ToolApprovalRequestContent>().Single();
    var s2 = await agent.CreateSessionAsync();
    provider?.SetMessages(s2, [.. stored]);
    try
    {
        var r = await agent.RunAsync(new ChatMessage(ChatRole.User, [req.CreateResponse(true)]), s2);
        Console.WriteLine($"PASS D history-in-session: '{r.Text}', provider={provider?.GetType().Name}, stored={stored.Count}, after={provider?.GetMessages(s2).Count}");
    }
    catch (Exception e) { Console.WriteLine($"FAIL D history-in-session: provider={provider?.GetType().Name ?? "null"} stored={stored.Count}: {e.Message[..Math.Min(160, e.Message.Length)]}"); }
}

// E: serialize the session at suspension (request pending), restore it later, send the response.
{
    var fake = new FakeChat(Call(), "Huế nắng");
    var agent = fake.AsAIAgent(instructions: "x", tools: [new ApprovalRequiredAIFunction(new WeatherTool())]);
    var s1 = await agent.CreateSessionAsync();
    var first = await agent.RunAsync(new List<ChatMessage> { new(ChatRole.User, "Huế?") }, s1);
    var req = first.Messages.SelectMany(m => m.Contents).OfType<ToolApprovalRequestContent>().Single();
    try
    {
        var saved = await agent.SerializeSessionAsync(s1);
        Console.WriteLine("  session at suspension: " + saved.GetRawText()[..Math.Min(700, saved.GetRawText().Length)]);
        var s2 = await agent.DeserializeSessionAsync(saved);
        var r = await agent.RunAsync(new ChatMessage(ChatRole.User, [req.CreateResponse(true)]), s2);
        Console.WriteLine($"PASS E save-at-suspension: '{r.Text}'");
        try { await agent.SerializeSessionAsync(s2); Console.WriteLine("PASS E2 serialize after approval"); }
        catch (Exception e) { Console.WriteLine($"FAIL E2 serialize after approval: {e.Message[..Math.Min(120, e.Message.Length)]}"); }
    }
    catch (Exception e) { Console.WriteLine($"FAIL E save-at-suspension: {e.Message[..Math.Min(160, e.Message.Length)]}"); }
}
