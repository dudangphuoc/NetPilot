using System.Collections.Concurrent;
using Copilot.Security;

namespace Copilot.Modules.Providers.Runtime;

public sealed class RateGate(IClock clock)
{
    private readonly ConcurrentDictionary<Guid, Queue<DateTimeOffset>> _windows = new();

    public bool TryAcquire(Guid connection, int? rpmLimit)
    {
        if (rpmLimit is not > 0) return true;
        var window = _windows.GetOrAdd(connection, _ => new Queue<DateTimeOffset>());
        lock (window)
        {
            var now = clock.UtcNow;
            while (window.Count > 0 && now - window.Peek() >= TimeSpan.FromMinutes(1)) window.Dequeue();
            if (window.Count >= rpmLimit) return false;
            window.Enqueue(now);
            return true;
        }
    }
}
