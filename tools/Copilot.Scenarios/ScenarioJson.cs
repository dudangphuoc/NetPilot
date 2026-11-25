using System.Text.Json.Serialization;

namespace Copilot.Scenarios;

[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(Weather))]
[JsonSerializable(typeof(TicketResult))]
public sealed partial class ScenarioJson : JsonSerializerContext;
