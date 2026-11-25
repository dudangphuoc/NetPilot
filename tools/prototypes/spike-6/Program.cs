using System.Text.Json;
using System.Text.Json.Serialization;
using Copilot.Spikes;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

// S6: the same AOT binary is an MCP stdio server (--server) and an MCP client that launches it.
if (args.Contains("--server"))
{
    var tool = McpServerTool.Create(
        (string city) => new McpWeather(city, 29),
        new McpServerToolCreateOptions { Name = "get_weather", Description = "Weather for a city", ReadOnly = true, SerializerOptions = S6Json.Default.Options });
    var options = new McpServerOptions { ServerInfo = new Implementation { Name = "spike6", Version = "1.0" }, ToolCollection = [tool] };
    await using var server = McpServer.Create(new StdioServerTransport("spike6"), options);
    await server.RunAsync();
    return 0;
}

var transport = new StdioClientTransport(new StdioClientTransportOptions { Name = "spike6", Command = Environment.ProcessPath!, Arguments = ["--server"] });
await using var client = await McpClient.CreateAsync(transport);
var tools = await client.ListToolsAsync();
foreach (var t in tools) Console.WriteLine($"[list] {t.Name}: {t.Description} | readOnly={t.ProtocolTool.Annotations?.ReadOnlyHint} | schema={t.JsonSchema.GetRawText()}");
var direct = await client.CallToolAsync("get_weather", new Dictionary<string, object?> { ["city"] = "Huế" });
Console.WriteLine($"[call] {string.Join(" ", direct.Content.OfType<TextContentBlock>().Select(c => c.Text))}");

IChatClient chat = new ChatClientBuilder(SpikeEnv.CreateChatClient()).UseFunctionInvocation().Build();
var r = await chat.GetResponseAsync("Thời tiết ở Huế? Dùng tool.", new ChatOptions { Tools = [.. tools] });
Console.WriteLine($"[agent] {r.Text.Trim()}");
return tools.Count == 1 ? 0 : 1;

record McpWeather(string City, int TemperatureC);

[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(McpWeather))]
[JsonSerializable(typeof(JsonElement))]
partial class S6Json : JsonSerializerContext;
