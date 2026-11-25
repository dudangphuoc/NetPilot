namespace Copilot.Cqrs;

/// <summary>Generated per assembly: runs the pipeline for requests it knows, null for others.</summary>
public interface IRequestDispatcher
{
    ValueTask<object?>? Dispatch(object request, IServiceProvider sp, IReadOnlyList<IRequestBehavior> behaviors, CancellationToken ct);
}
