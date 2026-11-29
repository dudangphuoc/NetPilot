using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.AI;

var tool = AIFunctionFactory.Create(
    ([Description("Mã ticket")] string ticketId, [Description("Trạng thái mới")] TicketStatus status, TicketPatch patch, int? priority = null) =>
        new TicketView(ticketId, status, patch.Note ?? "", patch.Tags.Length, priority ?? 0),
    "ticket_update", "Cập nhật ticket", S11Json.Default.Options);
Console.WriteLine($"[schema] {tool.JsonSchema}");

var callArgs = new AIFunctionArguments(new Dictionary<string, object?>
{
    ["ticketId"] = "T-1",
    ["status"] = JsonDocument.Parse("\"Closed\"").RootElement,
    ["patch"] = JsonDocument.Parse("""{"note":"đã xử lý","tags":["a","b"]}""").RootElement,
});
var result = await tool.InvokeAsync(callArgs);
Console.WriteLine($"[invoke] {result}");
var schema = tool.JsonSchema.GetRawText();
return schema.Contains("Mã ticket") && schema.Contains("Closed") && schema.Contains("tags") && result?.ToString()?.Contains("đã xử lý") == true ? 0 : 1;

[JsonConverter(typeof(JsonStringEnumConverter<TicketStatus>))]
enum TicketStatus { Open, Pending, Closed }

record TicketPatch([property: Description("Ghi chú")] string? Note, string[] Tags);

record TicketView(string Id, TicketStatus Status, string Note, int TagCount, int Priority);

[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(int?))]
[JsonSerializable(typeof(TicketStatus))]
[JsonSerializable(typeof(TicketPatch))]
[JsonSerializable(typeof(TicketView))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
partial class S11Json : JsonSerializerContext;
