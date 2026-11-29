namespace Copilot.Harness;

public interface IToolMiddleware
{
    int Order { get; }

    ValueTask<ToolDecision> DecideAsync(ToolCallContext call, CancellationToken cancellationToken);
}
