using Copilot.Harness;
using Copilot.Harness.Testing;
using Microsoft.Extensions.AI;

namespace Copilot.Scenarios;

public static partial class HarnessScenarios
{
    private static readonly ToolPlugin WeatherPlugin = new("weather", "Thời tiết", "Weather for a city", ["weather_*"], ["weather", "thời tiết"]);
    private static readonly ToolPlugin TicketPlugin = new("tickets", "Ticket", "Close or delete support tickets", ["ticket_*"], ["ticket"]);

    private static AgentLoop ExpertLoop(IChatClient model) =>
        new(model, new InMemoryAgentCatalog([new("auto", 1, "Copilot", "plugins:\n{{plugins}}\nloaded: {{loaded}}", [], [], true, new(), Dynamic: true)]),
            new ToolCatalog(SampleTools.All(), [], [WeatherPlugin, TicketPlugin]), [new SideEffectApproval()], [], new InMemoryRunStore(), new TemplateRenderer(),
            new Copilot.Security.SystemClock(TimeProvider.System));

    private static async Task<string?> ExpertLoadsToolsInLoop()
    {
        var model = new ScriptedChatClient(
            ScriptedTurn.Call(ExpertTools.Search, "s1", Args("query", "weather city")),
            ScriptedTurn.Call(ExpertTools.Load, "l1", new Dictionary<string, object?> { ["names"] = System.Text.Json.JsonDocument.Parse("""["weather"]""").RootElement }),
            ScriptedTurn.Call("weather_get", "w1", Args("city", "Huế")),
            ScriptedTurn.Say("31 độ"));
        var events = await Fixture.Collect(ExpertLoop(model).RunAsync(new RunRequest("auto", "t", [new ChatMessage(ChatRole.User, "xin chào")], []), default));
        var first = model.Requests[0].Options?.Tools?.Select(t => t.Name).ToList() ?? [];
        var third = model.Requests[2].Options?.Tools?.Select(t => t.Name).ToList() ?? [];
        var search = events.OfType<ToolCallCompleted>().First().ResultJson;
        return Expect(!first.Contains("weather_get") && first.Contains(ExpertTools.Search), $"first step tools: {string.Join(',', first)}")
            ?? Expect(search.Contains("\"weather\"", StringComparison.Ordinal), $"search: {search}")
            ?? Expect(third.Contains("weather_get") && !third.Contains("ticket_close"), $"after load: {string.Join(',', third)}")
            ?? Expect(Last<RunFinished>(events).Reason == "completed", "not completed")
            ?? Expect(events.OfType<ToolCallCompleted>().Count(e => !e.IsError) == 3, "tool results");
    }

    private static async Task<string?> ExpertPreloadsFromMessage()
    {
        var model = new ScriptedChatClient(ScriptedTurn.Say("ok"));
        await Fixture.Collect(ExpertLoop(model).RunAsync(new RunRequest("auto", "t", [new ChatMessage(ChatRole.User, "đóng ticket T-1")], []), default));
        var tools = model.Requests[0].Options?.Tools?.Select(t => t.Name).ToList() ?? [];
        var system = model.Requests[0].Messages[0].Text;
        return Expect(tools.Contains("ticket_close") && !tools.Contains("weather_get"), $"preloaded: {string.Join(',', tools)}")
            ?? Expect(system.Contains("- weather: Thời tiết", StringComparison.Ordinal) && system.Contains("loaded: ticket_*", StringComparison.Ordinal), $"prompt: {system}");
    }
}
