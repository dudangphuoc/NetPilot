using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Runs.Live;
using Copilot.Modules.Runs.Persistence;
using Copilot.Modules.Runs.Recording;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Scenarios;

public static partial class ChatScenarios
{
    /// <summary>FIX-13: a run executed by "another node" (no executor here) streams to a follower through NOTIFY,
    /// well before the 2 s polling fallback.</summary>
    private static async Task<string?> RemoteRunPushed(RunsFixture f)
    {
        var listener = ActivatorUtilities.CreateInstance<RunNotifications>(f.Get<IServiceProvider>());
        await listener.StartAsync(CancellationToken.None);
        try
        {
            var runId = "remote-" + Guid.CreateVersion7();
            var clock = f.Get<Copilot.Security.IClock>();
            await f.Get<IRunStore>().SaveAsync(new RunCheckpoint { RunId = runId, ThreadId = runId, Agent = "demo", Status = RunStatus.Running }, CancellationToken.None);
            await Task.Delay(300);
            var follow = f.FollowAsync(runId, 0);
            await Task.Delay(300);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            await WriteAsync(f, new TextDelta(runId, 1, clock.UtcNow, "m1", "xin chào"));
            await WriteAsync(f, new RunFinished(runId, 2, clock.UtcNow, "completed", 0, 0));
            var events = await follow;
            return Expect(events.OfType<TextDelta>().SingleOrDefault()?.Delta == "xin chào" && events.OfType<RunFinished>().Any(), $"events {events.Count}")
                ?? Expect(watch.ElapsedMilliseconds < 1500, $"remote events arrived after {watch.ElapsedMilliseconds} ms (polling, not NOTIFY)");
        }
        finally { await listener.StopAsync(CancellationToken.None); }
    }

    private static async Task WriteAsync(RunsFixture f, RunEvent e)
    {
        await using var scope = f.Get<IServiceScopeFactory>().CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWriteSession>().InsertEventAsync(e.RunId, e.Seq, e.At, e.GetType().Name,
            System.Text.Json.JsonSerializer.Serialize(e, e.GetType(), RunsJson.Default), CancellationToken.None);
    }
}
