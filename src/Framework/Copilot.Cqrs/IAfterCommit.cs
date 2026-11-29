namespace Copilot.Cqrs;

public interface IAfterCommit
{
    void Enqueue(string key, Func<CancellationToken, Task> work);
}
