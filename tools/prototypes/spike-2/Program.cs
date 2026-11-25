using Copilot.Spikes;
using Microsoft.Extensions.AI;

// S2: function calling loop (FunctionInvokingChatClient) with a hand-written AIFunction subclass, no AIFunctionFactory.
IChatClient client = new ChatClientBuilder(SpikeEnv.CreateChatClient())
    .UseFunctionInvocation(configure: f => f.MaximumIterationsPerRequest = 4)
    .Build();

var options = new ChatOptions { Tools = [new WeatherTool()] };
var messages = new List<ChatMessage> { new(ChatRole.User, "Thời tiết ở Hà Nội thế nào? Hãy dùng tool.") };

var response = await client.GetResponseAsync(messages, options);
Console.WriteLine($"[plain] calls={WeatherTool.Calls} | {response.Text.Trim()}");

var before = WeatherTool.Calls;
var sawCall = false;
await foreach (var update in client.GetStreamingResponseAsync([new ChatMessage(ChatRole.User, "Thời tiết ở Đà Nẵng? Dùng tool.")], options))
{
    foreach (var c in update.Contents)
        if (c is FunctionCallContent fc) { sawCall = true; Console.WriteLine($"[stream] call {fc.Name}({string.Join(",", fc.Arguments ?? new Dictionary<string, object?>())})"); }
        else if (c is FunctionResultContent fr) Console.WriteLine($"[stream] result {fr.Result}");
    Console.Write(update.Text);
}
Console.WriteLine();
Console.WriteLine($"[stream] calls={WeatherTool.Calls - before} sawCallEvent={sawCall}");
return WeatherTool.Calls >= 2 ? 0 : 1;
