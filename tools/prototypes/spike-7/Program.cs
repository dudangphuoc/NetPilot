using System.Text.Json;
using System.Text.Json.Nodes;
using A2A;
using Copilot.Spikes;

// S7: A2A 1.0 client + agent card in AOT, against a mock JSON-RPC endpoint that echoes the user text.
var card = new AgentCard
{
    Name = "copilot-hello",
    Description = "Agent thử A2A",
    Version = "1.0.0",
    Skills = [new AgentSkill { Id = "weather", Name = "Weather", Description = "Thời tiết", Tags = ["demo"] }],
};
var cardJson = JsonSerializer.Serialize(card, A2AJsonUtilities.DefaultOptions.GetTypeInfo(typeof(AgentCard)));
Console.WriteLine($"[card] {cardJson}");

var reply = new Message { Role = Role.Agent, MessageId = "m-2", Parts = [Part.FromText("echo")] };
await using var mock = new MockServer(5307, (path, body) =>
{
    var req = JsonNode.Parse(body)!;
    var text = req["params"]?["message"]?["parts"]?[0]?["text"]?.GetValue<string>() ?? "?";
    reply.Parts = [Part.FromText("echo: " + text)];
    var result = JsonSerializer.SerializeToNode(new SendMessageResponse { Message = reply }, A2AJsonUtilities.DefaultOptions.GetTypeInfo(typeof(SendMessageResponse)));
    var rpc = new JsonObject { ["jsonrpc"] = "2.0", ["id"] = req["id"]?.DeepClone(), ["result"] = result };
    return ("application/json", rpc.ToJsonString());
});

var client = new A2AClient(new Uri("http://127.0.0.1:5307/a2a"), new HttpClient());
var response = await client.SendMessageAsync(new SendMessageRequest
{
    Message = new Message { Role = Role.User, MessageId = "m-1", Parts = [Part.FromText("Xin chào agent")] },
});
var answer = response.Message?.Parts[0].Text;
Console.WriteLine($"[request] {mock.Requests[0]}");
Console.WriteLine($"[response] case={response.PayloadCase} text={answer}");
return answer == "echo: Xin chào agent" ? 0 : 1;
