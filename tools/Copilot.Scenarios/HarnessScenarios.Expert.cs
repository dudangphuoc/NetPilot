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
        var model = new ScriptedChatClient(ScriptedTurn.Say("ok"), ScriptedTurn.Say("ok"));
        await Fixture.Collect(ExpertLoop(model).RunAsync(new RunRequest("auto", "t", [new ChatMessage(ChatRole.User, "đóng ticket T-1")], []), default));
        var tools = model.Requests[0].Options?.Tools?.Select(t => t.Name).ToList() ?? [];
        var system = model.Requests[0].Messages[0].Text;
        return Expect(tools.Contains("ticket_close") && !tools.Contains("weather_get"), $"preloaded: {string.Join(',', tools)}")
            ?? Expect(system.Contains("- weather: Thời tiết", StringComparison.Ordinal) && system.Contains("loaded: ticket_*", StringComparison.Ordinal), $"prompt: {system}");
    }

    /// <summary>C-51: only the latest question routes; a routed answer without its tool is retried once (the dropped
    /// answer never streams); a model that still refuses keeps its second answer.</summary>
    private static async Task<string?> ExpertRouteAndCheck()
    {
        var thanks = new ScriptedChatClient(ScriptedTurn.Say("Không có gì!"));
        var history = new List<ChatMessage>
        {
            new(ChatRole.User, "Thời tiết Huế?"), new(ChatRole.Assistant, "Huế nắng, theo weather_get."), new(ChatRole.User, "cảm ơn"),
        };
        var chat = await Fixture.Collect(ExpertLoop(thanks).RunAsync(new RunRequest("auto", "t", history, []), default));
        var chatTools = thanks.Requests[0].Options?.Tools?.Select(t => t.Name).ToList() ?? [];

        var lazy = new ScriptedChatClient(ScriptedTurn.Say("Huế chắc nắng."), ScriptedTurn.Call("weather_get", "w1", Args("city", "Huế")), ScriptedTurn.Say("31 độ"));
        var fixedRun = await Fixture.Collect(ExpertLoop(lazy).RunAsync(new RunRequest("auto", "t", [new ChatMessage(ChatRole.User, "Thời tiết Huế hôm nay?")], []), default));
        var retry = lazy.Requests[1];
        var text = string.Concat(fixedRun.OfType<TextDelta>().Select(d => d.Delta));

        var stubborn = new ScriptedChatClient(ScriptedTurn.Say("A"), ScriptedTurn.Say("B"));
        var stubbornRun = await Fixture.Collect(ExpertLoop(stubborn).RunAsync(new RunRequest("auto", "t", [new ChatMessage(ChatRole.User, "thời tiết Huế")], []), default));
        var seqs = stubbornRun.Select(e => e.Seq).ToList();

        string Outcome(List<RunEvent> events, string node) => events.OfType<NodeExited>().LastOrDefault(n => n.Node == node)?.Outcome ?? "";
        return Expect(Outcome(chat, RunNodes.Route) == "chat" && !chatTools.Contains("weather_get") && chat.OfType<NodeEntered>().All(n => n.Node != RunNodes.Check),
                $"thanks routed {Outcome(chat, RunNodes.Route)}, tools {string.Join(',', chatTools)}")
            ?? Expect(Outcome(fixedRun, RunNodes.Route) == "weather" && Outcome(fixedRun, RunNodes.Check) == "retried: tool called", $"route/check: {Outcome(fixedRun, RunNodes.Check)}")
            ?? Expect(retry.Options?.ToolMode is RequiredChatToolMode && retry.Messages.Last().Text.Contains("weather_get", StringComparison.Ordinal),
                "retry must require a tool and name it")
            ?? Expect(text == "31 độ" && fixedRun.OfType<ToolCallStarted>().Any(c => c.Tool == "weather_get"), $"answer streamed: {text}")
            ?? Expect(Outcome(fixedRun, RunNodes.Work).StartsWith("answered", StringComparison.Ordinal), $"work: {Outcome(fixedRun, RunNodes.Work)}")
            ?? Expect(string.Concat(stubbornRun.OfType<TextDelta>().Select(d => d.Delta)) == "B" && Outcome(stubbornRun, RunNodes.Check) == "retried: still no tool",
                "a model that still refuses keeps its second answer")
            ?? Expect(seqs.SequenceEqual(seqs.Order()) && seqs.Distinct().Count() == seqs.Count, "event seq must increase")
            ?? Expect(ExpertTools.Mentions("Thời tiết Huế?", ["thời tiết"]) && !ExpertTools.Mentions("theory of mind", ["theo"]), "whole-word keywords");
    }
}
