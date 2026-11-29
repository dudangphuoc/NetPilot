namespace Copilot.Harness;

public interface IAgentRunner
{
    IAsyncEnumerable<RunEvent> RunAsync(RunRequest request, CancellationToken cancellationToken);

    IAsyncEnumerable<RunEvent> ResumeAsync(ResumeRequest request, CancellationToken cancellationToken);
}
