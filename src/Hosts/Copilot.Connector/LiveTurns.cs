using System.Collections.Concurrent;

namespace Copilot.Connector;

/// <summary>Paused sessions by continuation id; the sweeper drops those idle longer than <see cref="Keep"/>
/// (a slower approval makes the server start over with a transcript).</summary>
public sealed class LiveTurns(TimeProvider time, CopilotRuntime runtime, ILogger<LiveTurns> log) : BackgroundService
{
    public static readonly TimeSpan Keep = TimeSpan.FromMinutes(10);
    private readonly ConcurrentDictionary<string, LiveTurn> _turns = new();

    public void Add(LiveTurn turn) => _turns[turn.Id] = turn;

    public LiveTurn? Find(string id) => _turns.TryGetValue(id, out var t) ? t : null;

    public async Task RemoveAsync(LiveTurn turn)
    {
        _turns.TryRemove(turn.Id, out _);
        turn.Abandon();
        if (turn.Session is not { } session) return;
        var sessionId = session.SessionId;
        await session.DisposeAsync();
        try { await runtime.Client.DeleteSessionAsync(sessionId, CancellationToken.None); }
        catch (Exception e) { log.LogWarning("Could not delete Copilot session: {Message}", e.Message); }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
            foreach (var turn in _turns.Values.Where(t => time.GetUtcNow() - t.IdleSince > Keep).ToList())
                await RemoveAsync(turn);
    }
}
