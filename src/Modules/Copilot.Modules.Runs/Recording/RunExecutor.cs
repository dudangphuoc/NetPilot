using System.Collections.Concurrent;
using Copilot.Harness;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Runs.Recording;

/// <summary>Background execution of runs (chat turns, resumes, interrupted runs) so they finish without the client;
/// clients follow the event log. One execution per run; Cancel stops it.</summary>
public sealed class RunExecutor(IAgentRunner runner, Live.RunEventHub hub, ILogger<RunExecutor> log)
{
    private readonly ConcurrentDictionary<string, (Task Task, CancellationTokenSource Cancel)> _active = new();

    public bool Start(ResumeRequest request) => Start(request.RunId, ct => runner.ResumeAsync(request, ct));

    /// <summary>Starts a new run (RunRequest.RunId set by the caller) in the background.</summary>
    public bool Start(RunRequest request) => Start(request.RunId ?? throw new ArgumentException("RunId is required"), ct => runner.RunAsync(request, ct));

    private bool Start(string runId, Func<CancellationToken, IAsyncEnumerable<RunEvent>> events)
    {
        var cts = new CancellationTokenSource();
        var gate = new TaskCompletionSource();
        var task = gate.Task.ContinueWith(async opened =>
        {
            using var activity = HarnessTelemetry.Start("agent.run", runId);
            try { await foreach (var item in events(cts.Token)) { } }
            catch (OperationCanceledException) when (cts.IsCancellationRequested) { }
            catch (Exception e) when (e is not OutOfMemoryException) { log.LogError(e, "background run {Run} failed", runId); }
            finally { _active.TryRemove(runId, out _); hub.EndProducing(runId); cts.Dispose(); }
        }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default).Unwrap();
        if (!_active.TryAdd(runId, (task, cts)))
        {
            cts.Dispose();
            return false;
        }
        hub.BeginProducing(runId);
        gate.SetResult();
        return true;
    }

    public int ActiveCount => _active.Count;

    public bool Cancel(string runId)
    {
        if (!_active.TryGetValue(runId, out var entry)) return false;
        entry.Cancel.Cancel();
        return true;
    }

    /// <summary>Completes when the run's background execution (if any) ends.</summary>
    public Task WaitAsync(string runId) => _active.TryGetValue(runId, out var entry) ? entry.Task : Task.CompletedTask;
}
