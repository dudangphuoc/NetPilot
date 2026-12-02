namespace Copilot.Harness;

public interface IRunContextSource
{
    ValueTask<RunContext> GetAsync(RunContextRequest request, CancellationToken cancellationToken);
}
