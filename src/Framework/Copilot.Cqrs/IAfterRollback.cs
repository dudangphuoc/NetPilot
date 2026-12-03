namespace Copilot.Cqrs;

public interface IAfterRollback
{
    void Enqueue(string key, Func<CancellationToken, Task> work);
}
