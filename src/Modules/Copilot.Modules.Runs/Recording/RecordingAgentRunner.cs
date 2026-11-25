using System.Runtime.CompilerServices;
using System.Text.Json;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Runs.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Runs.Recording;

/// <summary>The channels' IAgentRunner: runs AgentLoop and stores events (replay by after_seq), approvals, thread
/// answers and a heartbeat (≤ 10 s); publishes live events to the hub.</summary>
public sealed class RecordingAgentRunner(IAgentEngine inner, IServiceScopeFactory scopes, IClock clock, Live.RunEventHub hub, Threads.ThreadWriter threads, IRunStore store)
    : IAgentRunner
{
    public static readonly TimeSpan HeartbeatEvery = TimeSpan.FromSeconds(10);

    public IAsyncEnumerable<RunEvent> RunAsync(RunRequest request, CancellationToken cancellationToken) =>
        RecordAsync(inner.RunAsync(request, cancellationToken), Parse(request.WorkspaceId), cancellationToken);

    public async IAsyncEnumerable<RunEvent> ResumeAsync(ResumeRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        Guid? workspace;
        await using (var scope = scopes.CreateAsyncScope())
            workspace = (await scope.ServiceProvider.GetRequiredService<IReadSession>().GetRunAsync(request.RunId, cancellationToken))?.WorkspaceId;
        await foreach (var e in RecordAsync(inner.ResumeAsync(request, cancellationToken), workspace, cancellationToken)) yield return e;
    }

    private async IAsyncEnumerable<RunEvent> RecordAsync(IAsyncEnumerable<RunEvent> events, Guid? workspace, [EnumeratorCancellation] CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        var lastBeat = DateTimeOffset.MinValue;
        await foreach (var e in events.WithCancellation(ct))
        {
            if (e.Seq > 0)
            {
                await db.InsertEventAsync(e.RunId, e.Seq, e.At, e.GetType().Name, JsonSerializer.Serialize(e, e.GetType(), RunsJson.Default), ct);
                if (e is ApprovalRequested a) await db.InsertApprovalAsync(a.ApprovalId, a.RunId, workspace, a.CallId, a.Tool, a.ArgsJson, a.Rule, a.At, ct);
                if (e is RunFinished && await store.LoadAsync(e.RunId, ct) is { } finished) await threads.OnRunFinishedAsync(finished, ct);
                hub.Publish(e);
                if (clock.UtcNow - lastBeat >= HeartbeatEvery && e is not (RunStarted or RunFinished or RunFailed or RunSuspended))
                {
                    await db.HeartbeatAsync(e.RunId, clock.UtcNow, ct);
                    lastBeat = clock.UtcNow;
                }
            }
            yield return e;
        }
    }

    private static Guid? Parse(string? id) => Guid.TryParse(id, out var g) ? g : null;
}
