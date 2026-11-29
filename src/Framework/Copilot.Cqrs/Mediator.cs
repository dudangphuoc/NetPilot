namespace Copilot.Cqrs;

public sealed class Mediator(IServiceProvider sp, IEnumerable<IRequestDispatcher> dispatchers, IEnumerable<IRequestBehavior> behaviors) : IMediator
{
    private readonly IRequestDispatcher[] _dispatchers = [.. dispatchers];
    private readonly IRequestBehavior[] _behaviors = [.. behaviors];

    public ValueTask<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken ct = default) => DispatchAsync<TResult>(command, ct);

    public ValueTask<TResult> Query<TResult>(IQuery<TResult> query, CancellationToken ct = default) => DispatchAsync<TResult>(query, ct);

    private async ValueTask<TResult> DispatchAsync<TResult>(object request, CancellationToken ct)
    {
        foreach (var d in _dispatchers)
            if (d.Dispatch(request, sp, _behaviors, ct) is { } pending)
                return (TResult)(await pending)!;
        throw new InvalidOperationException("No handler for " + request.GetType().Name);
    }
}
