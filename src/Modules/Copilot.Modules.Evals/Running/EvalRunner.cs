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

/// <summary>Runs a suite in the background, one case after the other, against the live model through the agent loop
/// (no thread is written); each case gets 5 minutes. The result row is written once at the end.</summary>
public sealed class EvalRunner(IAgentEngine engine, IServiceScopeFactory scopes, IClock clock, ILogger<EvalRunner> log)
{
    public void Start(Guid runId, Guid workspaceId, Guid userId, IReadOnlyList<CaseRow> cases) =>
        _ = Task.Run(async () =>
        {
            var results = new List<CaseResult>();
            try
            {
                foreach (var c in cases) results.Add(await RunCaseAsync(c, workspaceId, userId));
                await FinishAsync(runId, workspaceId, "completed", results);
            }
            catch (Exception e)
            {
                log.LogError(e, "eval run {RunId} failed", runId);
                await FinishAsync(runId, workspaceId, "failed", results);
            }
        });

    public async Task<CaseResult> RunCaseAsync(CaseRow c, Guid workspaceId, Guid userId)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        var started = Stopwatch.GetTimestamp();
        var text = new System.Text.StringBuilder();
        var tools = new List<string>();
        string? error = null;
        var request = new RunRequest(c.Agent, "eval-" + c.Id, [new ChatMessage(ChatRole.User, c.Input)], [], userId.ToString(), workspaceId.ToString(),
            Environment: RunEnvironment.Dev);
        try
        {
            await foreach (var e in engine.RunAsync(request, timeout.Token))
            {
                if (e is TextDelta d) text.Append(d.Delta);
                else if (e is ToolCallStarted t) tools.Add(t.Tool);
                else if (e is RunFailed f) error = $"{f.Code}: {f.Message}";
                else if (e is RunSuspended) error = "run waits for an approval";
            }
        }
        catch (OperationCanceledException) { error = "timeout (5 min)"; }
        var answer = text.ToString();
        var failures = EvalCheck.Failures(EvalsJson.ParseCriteria(c.Criteria), answer, tools);
        if (error is not null) failures = [error, .. failures];
        return new CaseResult(c.Id, c.Name, failures.Length == 0, failures, answer.Length > 4000 ? answer[..4000] : answer, [.. tools],
            (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds);
    }

    private async Task FinishAsync(Guid runId, Guid workspaceId, string status, List<CaseResult> results)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWriteSession>().FinishRunAsync(workspaceId, runId, status, results.Count(r => r.Passed),
            EvalsJson.Write([.. results]), clock.UtcNow, CancellationToken.None);
    }
}
