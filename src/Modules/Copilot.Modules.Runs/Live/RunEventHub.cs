using System.Collections.Concurrent;
using System.Threading.Channels;
using Copilot.Harness;

namespace Copilot.Modules.Runs.Live;

/// <summary>In-process fan-out of live run events to stream subscribers (low latency); the database log covers
/// reconnects and runs executed by another process.</summary>
public sealed class RunEventHub
{
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Channel<RunEvent>, byte>> _subscribers = new();
    private readonly ConcurrentDictionary<string, byte> _producing = new();

    public ChannelReader<RunEvent> Subscribe(string runId, out Action unsubscribe)
    {
        var channel = Channel.CreateUnbounded<RunEvent>(new UnboundedChannelOptions { SingleReader = true });
        var set = _subscribers.GetOrAdd(runId, _ => new());
        set[channel] = 0;
        unsubscribe = () => set.TryRemove(channel, out _);
        return channel.Reader;
    }

    /// <summary>True while this process executes the run (live events will arrive here).</summary>
    public bool IsProducing(string runId) => _producing.ContainsKey(runId);

    public void BeginProducing(string runId) => _producing[runId] = 0;

    public void EndProducing(string runId)
    {
        _producing.TryRemove(runId, out _);
        if (_subscribers.TryGetValue(runId, out var set))
            foreach (var channel in set.Keys) channel.Writer.TryComplete();
    }

    private TaskCompletionSource _changed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Completes on the next run change seen through NOTIFY (any node); WatchRuns waits on it.</summary>
    public Task NextChangeAsync() => Volatile.Read(ref _changed).Task;

    /// <summary>NOTIFY copilot_run_event: wake followers of a run another node executes, and run-list watchers.</summary>
    public void Nudge(string runId)
    {
        Interlocked.Exchange(ref _changed, new(TaskCreationOptions.RunContinuationsAsynchronously)).TrySetResult();
        if (IsProducing(runId) || !_subscribers.TryGetValue(runId, out var set)) return;
        foreach (var channel in set.Keys) channel.Writer.TryWrite(new RemoteNews(runId));
    }

    public void Publish(RunEvent e)
    {
        if (!_subscribers.TryGetValue(e.RunId, out var set)) return;
        foreach (var channel in set.Keys) channel.Writer.TryWrite(e);
    }
}
