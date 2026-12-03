using Copilot.Cqrs;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Identity.Access;

public sealed class AfterRollbackQueue(ILogger<AfterRollbackQueue> log) : IAfterRollback
{
    private readonly Dictionary<string, Func<CancellationToken, Task>> _work = [];

    public void Enqueue(string key, Func<CancellationToken, Task> work) => _work[key] = work;

    public async Task RunAsync(CancellationToken ct)
    {
        var batch = _work.ToList();
        _work.Clear();
        foreach (var (key, work) in batch)
        {
            try { await work(ct); }
            catch (Exception e) { log.LogWarning(e, "cleanup {Key} after a rolled back request failed", key); }
        }
    }

    public void Clear() => _work.Clear();
}
