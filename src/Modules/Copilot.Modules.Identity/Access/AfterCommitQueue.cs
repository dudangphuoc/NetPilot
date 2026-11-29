using Copilot.Cqrs;

namespace Copilot.Modules.Identity.Access;

public sealed class AfterCommitQueue : IAfterCommit
{
    private readonly Dictionary<string, Func<CancellationToken, Task>> _work = [];

    public void Enqueue(string key, Func<CancellationToken, Task> work) => _work[key] = work;

    public async Task RunAsync(CancellationToken ct)
    {
        var batch = _work.Values.ToList();
        _work.Clear();
        foreach (var work in batch) await work(ct);
    }

    public void Clear() => _work.Clear();
}
