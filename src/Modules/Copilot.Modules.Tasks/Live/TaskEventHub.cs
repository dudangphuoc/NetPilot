using System.Collections.Concurrent;
using System.Threading.Channels;

namespace Copilot.Modules.Tasks.Live;

public sealed class TaskEventHub
{
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Channel<TaskEvent>, byte>> _subscribers = new();

    public ChannelReader<TaskEvent> Subscribe(string workspaceId, out Action unsubscribe)
    {
        var channel = Channel.CreateUnbounded<TaskEvent>(new UnboundedChannelOptions { SingleReader = true });
        var set = _subscribers.GetOrAdd(workspaceId, _ => new());
        set[channel] = 0;
        unsubscribe = () =>
        {
            set.TryRemove(channel, out _);
            channel.Writer.TryComplete();
        };
        return channel.Reader;
    }

    public void Publish(TaskEvent e)
    {
        if (!_subscribers.TryGetValue(e.WorkspaceId, out var set)) return;
        foreach (var channel in set.Keys) channel.Writer.TryWrite(e);
    }
}
