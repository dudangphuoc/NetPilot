using System.Diagnostics;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Evals.Cases;
using Copilot.Modules.Evals.Persistence;
using Copilot.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Evals.Running;

/// <summary>Runs a suite in the background through the agent loop (no thread written): each case Repeats times, 5 min
/// each, on Model (empty: workspace default); results saved after every case (C-50).</summary>
public sealed class EvalRunner(IAgentEngine engine, IServiceScopeFactory scopes, IClock clock, ILogger<EvalRunner> log)
{
    public void Start(Guid runId, Guid workspaceId, Guid userId, IReadOnlyList<CaseRow> cases, string model = "", int repeats = 1) =>
        _ = Task.Run(async () =>
        {
            var results = new List<CaseResult>();
            try
            {
                foreach (var c in cases)
                    for (var r = 1; r <= repeats; r++)
                    {
                        results.Add(await RunCaseAsync(c, workspaceId, userId, model, r));
                        await ProgressAsync(runId, workspaceId, results);
                    }
                await FinishAsync(runId, workspaceId, "completed", results);
            }
            catch (Exception e)
            {
                log.LogError(e, "eval run {RunId} failed", runId);
                await FinishAsync(runId, workspaceId, "failed", results);
            }
        });

    public async Task<CaseResult> RunCaseAsync(CaseRow c, Guid workspaceId, Guid userId, string model = "", int repeat = 1)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        var started = Stopwatch.GetTimestamp();
        var text = new System.Text.StringBuilder();
        var tools = new List<string>();
        var names = new Dictionary<string, string>();
        var calls = new List<(string Tool, string Args)>();
        int steps = 0, toolErrors = 0;
        string? error = null;
        var history = EvalsJson.ParseHistory(c.History).Select((m, i) => new ChatMessage(i % 2 == 0 ? ChatRole.User : ChatRole.Assistant, m));
        var request = new RunRequest(c.Agent, "eval-" + c.Id, [.. history, new ChatMessage(ChatRole.User, c.Input)], [], userId.ToString(), workspaceId.ToString(),
            Model: model.Length > 0 ? model : null, Environment: RunEnvironment.Dev);
        try
        {
            await foreach (var e in engine.RunAsync(request, timeout.Token))
            {
                switch (e)
                {
                    case TextDelta d: text.Append(d.Delta); break;
                    case StepStarted { Kind: "model" }: steps++; break;
                    case ToolCallStarted t: tools.Add(t.Tool); names[t.CallId] = t.Tool; break;
                    case ToolCallArguments a: calls.Add((names.GetValueOrDefault(a.CallId, ""), a.ArgsJson)); break;
                    case ToolCallCompleted { IsError: true }: toolErrors++; break;
                    case RunFailed f: error = $"{f.Code}: {f.Message}"; break;
                    case RunSuspended: error = "run waits for an approval"; break;
                }
            }
        }
        catch (OperationCanceledException) { error = "timeout (5 min)"; }
        var answer = text.ToString();
        var criteria = EvalsJson.ParseCriteria(c.Criteria);
        var failures = EvalCheck.Failures(criteria, answer, tools, calls);
        if (error is not null) failures = [error, .. failures];
        return new CaseResult(c.Id, c.Name, failures.Length == 0, failures, answer.Length > 4000 ? answer[..4000] : answer, [.. tools],
            (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds, repeat, EvalCheck.Decision(criteria, tools), steps, toolErrors,
            [.. calls.Select(x => $"{x.Tool} {(x.Args.Length > 200 ? x.Args[..200] : x.Args)}")]);
    }

    private async Task ProgressAsync(Guid runId, Guid workspaceId, List<CaseResult> results)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWriteSession>().ProgressRunAsync(workspaceId, runId, results.Count(r => r.Passed),
            EvalsJson.Write([.. results]), CancellationToken.None);
    }

    private async Task FinishAsync(Guid runId, Guid workspaceId, string status, List<CaseResult> results)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWriteSession>().FinishRunAsync(workspaceId, runId, status, results.Count(r => r.Passed),
            EvalsJson.Write([.. results]), clock.UtcNow, CancellationToken.None);
    }
}
