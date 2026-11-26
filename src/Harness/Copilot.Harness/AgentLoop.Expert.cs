using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;

namespace Copilot.Harness;

public sealed partial class AgentLoop
{
    private static IReadOnlyList<string> PatternsOf(AgentDefinition agent, RunCheckpoint run) =>
        agent.Dynamic ? [.. agent.Tools, .. run.LoadedTools] : agent.Tools;

    private void Preload(AgentDefinition agent, RunCheckpoint run, IEnumerable<ChatMessage> input)
    {
        if (!agent.Dynamic) return;
        var text = string.Join(' ', input.Select(m => m.Text));
        foreach (var plugin in tools.Plugins.Where(p => ExpertTools.Score(text, p.Key, p.Name, string.Join(' ', p.Keywords)) > 0))
            foreach (var pattern in plugin.Tools.Where(t => !run.LoadedTools.Contains(t))) run.LoadedTools.Add(pattern);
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
        return AddResult(run, call.CallId, new JsonObject { ["loaded"] = loaded, ["active"] = new JsonArray([.. run.LoadedTools.Select(t => (JsonNode?)t)]) }.ToJsonString(), false);
    }
}
