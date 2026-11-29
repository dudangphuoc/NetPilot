namespace Copilot.Cqrs;

public interface IRequestDispatcher
{
    ValueTask<object?>? Dispatch(object request, IServiceProvider sp, IReadOnlyList<IRequestBehavior> behaviors, CancellationToken ct);
}
