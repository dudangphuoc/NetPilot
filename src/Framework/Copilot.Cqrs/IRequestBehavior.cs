namespace Copilot.Cqrs;

public interface IRequestBehavior
{
    ValueTask<object?> Handle(RequestContext context, Func<ValueTask<object?>> next, CancellationToken ct);
}
