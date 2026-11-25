namespace Copilot.Harness;

/// <summary>Runs agents and streams their events; a run may suspend and be resumed later.</summary>
public interface IAgentRunner
{
    IAsyncEnumerable<RunEvent> RunAsync(RunRequest request, CancellationToken cancellationToken);

    IAsyncEnumerable<RunEvent> ResumeAsync(ResumeRequest request, CancellationToken cancellationToken);
}
