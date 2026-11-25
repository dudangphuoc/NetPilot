namespace Copilot.Harness;

/// <summary>Decides whether a tool call may run; the first non-Allow decision in Order wins (20/04 §1).</summary>
public interface IToolMiddleware
{
    int Order { get; }

    ValueTask<ToolDecision> DecideAsync(ToolCallContext call, CancellationToken cancellationToken);
}
