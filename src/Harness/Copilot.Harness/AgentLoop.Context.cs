using Microsoft.Extensions.AI;

namespace Copilot.Harness;

public sealed partial class AgentLoop
{
    private async ValueTask<string> ContextAsync(bool dynamic, RunCheckpoint run, string question, IReadOnlyList<string> toolNames, CancellationToken ct)
    {
        if (contexts is null) return "";
        using var activity = HarnessTelemetry.Start("agent.context", run.RunId);
        RunContext context;
        try
        {
            context = await contexts.GetAsync(new RunContextRequest(ScopeOf(run), question, toolNames, [.. run.AttachedContexts]), ct);
        }
        catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            HarnessTelemetry.Fail(activity, "CONTEXT_UNAVAILABLE", e.Message);
            return "";
        }
        foreach (var key in context.Attached.Where(k => !run.AttachedContexts.Contains(k))) run.AttachedContexts.Add(key);
        if (dynamic)
            foreach (var pattern in context.ToolPatterns.Where(p => !run.LoadedTools.Contains(p)))
                if (run.LoadedTools.Count < ExpertTools.MaxLoaded) run.LoadedTools.Add(pattern);
        activity?.SetTag("copilot.context_chars", context.Text.Length);
        return context.Text;
    }

    private async ValueTask<IReadOnlyList<string>> ToolNamesAsync(bool dynamic, IEnumerable<string> patterns, RunCheckpoint run, CancellationToken ct)
    {
        if (contexts is null) return [];
        List<string> names = [.. (await tools.ResolveAsync([.. patterns], ScopeOf(run), ct)).Select(t => t.Name)];
        if (dynamic && run.LoadedTools.Count < ExpertTools.MaxLoaded) names.Add(ExpertTools.Load);
        return names;
    }

    private async ValueTask<string> AttachContextAsync(bool dynamic, RunCheckpoint run, IEnumerable<string> patterns, CancellationToken ct)
    {
        if (contexts is null) return "";
        var question = run.Messages.LastOrDefault(m => m.Role == ChatRole.User)?.Text ?? "";
        return await ContextAsync(dynamic, run, question, await ToolNamesAsync(dynamic, patterns, run, ct), ct);
    }
}
