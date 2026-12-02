using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;

namespace Copilot.Harness;

public sealed partial class AgentLoop
{
    private static IReadOnlyList<string> PatternsOf(AgentDefinition agent, RunCheckpoint run) =>
        agent.Dynamic ? [.. agent.Tools, .. run.LoadedTools] : agent.Tools;

    private IEnumerable<RunEvent> Route(AgentDefinition agent, RunCheckpoint run, IEnumerable<ChatMessage> input)
    {
        if (!agent.Dynamic) yield break;
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        var question = input.LastOrDefault(m => m.Role == ChatRole.User)?.Text ?? "";
        yield return new NodeEntered(run.RunId, ++run.Seq, clock.UtcNow, RunNodes.Route, question.Length > 120 ? question[..120] + "…" : question);
        foreach (var plugin in tools.Plugins.Where(p => ExpertTools.Mentions(question, p.Keywords)))
        {
            run.RoutedPlugins.Add(plugin.Key);
            foreach (var pattern in plugin.Tools.Where(t => !run.LoadedTools.Contains(t))) run.LoadedTools.Add(pattern);
        }
        yield return new NodeExited(run.RunId, ++run.Seq, clock.UtcNow, RunNodes.Route, run.RoutedPlugins.Count == 0 ? "chat" : string.Join(", ", run.RoutedPlugins),
            (long)System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds);
    }

    private string PluginList() =>
        tools.Plugins.Count == 0 ? "(none)" : string.Join('\n', tools.Plugins.Select(p => $"- {p.Key}: {p.Name} — {p.Description}"));

    private async ValueTask<RunEvent> RunMetaAsync(RunCheckpoint run, FunctionCallContent call, CancellationToken ct)
    {
        var available = await tools.AvailableAsync(ScopeOf(run), ct);
        if (call.Name == ExpertTools.Search)
            return AddResult(run, call.CallId, ExpertTools.SearchResult(ExpertTools.Names(call.Arguments, "query"), tools.Plugins, available), false);
        var loaded = new JsonArray();
        foreach (var name in ExpertTools.Names(call.Arguments, "names").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            IEnumerable<string> patterns = tools.Plugins.FirstOrDefault(p => p.Key == name)?.Tools ?? (available.Any(t => t.Name == name) ? [name] : []);
            foreach (var pattern in patterns.Where(p => !run.LoadedTools.Contains(p) && run.LoadedTools.Count < ExpertTools.MaxLoaded))
            {
                run.LoadedTools.Add(pattern);
                loaded.Add((JsonNode?)pattern);
            }
        }
        var context = loaded.Count == 0 ? "" : await AttachContextAsync(true, run, [.. loaded.Select(p => (string)p!)], ct);
        var result = new JsonObject { ["loaded"] = loaded, ["active"] = new JsonArray([.. run.LoadedTools.Select(t => (JsonNode?)t)]) };
        if (context.Length > 0) result["context"] = context;
        return AddResult(run, call.CallId, result.ToJsonString(), false);
    }
}
