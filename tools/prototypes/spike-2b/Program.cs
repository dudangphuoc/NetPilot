using System.ComponentModel;
using Copilot.Spikes;
using Microsoft.Extensions.AI;

// S2b: does AIFunctionFactory.Create (reflection over a delegate) survive Native AOT?
IChatClient client = new ChatClientBuilder(SpikeEnv.CreateChatClient()).UseFunctionInvocation().Build();
var calls = 0;
var tool = AIFunctionFactory.Create(
    [Description("Current weather for a city")] (string city) => { calls++; return new WeatherResult(city, 30, "rain"); },
    "get_weather",
    serializerOptions: SpikeJson.Default.Options);
Console.WriteLine($"[schema] {tool.JsonSchema}");
var r = await client.GetResponseAsync("Thời tiết ở Hà Nội? Dùng tool.", new ChatOptions { Tools = [tool] });
Console.WriteLine($"[run] calls={calls} | {r.Text.Trim()}");
return calls > 0 ? 0 : 1;
