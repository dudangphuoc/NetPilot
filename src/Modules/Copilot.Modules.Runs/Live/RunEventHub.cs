using System.Collections.Concurrent;
using System.Threading.Channels;
using Copilot.Harness;

namespace Copilot.Modules.Runs.Live;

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

    public bool IsProducing(string runId) => _producing.ContainsKey(runId);

    public void BeginProducing(string runId) => _producing[runId] = 0;

    public void EndProducing(string runId)
    {
        _producing.TryRemove(runId, out _);
        if (_subscribers.TryGetValue(runId, out var set))
            foreach (var channel in set.Keys) channel.Writer.TryComplete();
    }

    private TaskCompletionSource _changed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task NextChangeAsync() => Volatile.Read(ref _changed).Task;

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
