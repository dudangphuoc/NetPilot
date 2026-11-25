using Copilot.Harness;

namespace Copilot.Modules.Maf;

/// <summary>Routes MAF agents to MafLoop and everything else to AgentLoop (one engine for the recorder).</summary>
public sealed class MafEngine(AgentLoop loop, MafLoop maf, MafRegistry registry, IRunStore store) : IAgentEngine
{
    public IAsyncEnumerable<RunEvent> RunAsync(RunRequest request, CancellationToken cancellationToken) =>
        registry.Find(request.Agent) is not null ? maf.RunAsync(request, cancellationToken) : loop.RunAsync(request, cancellationToken);

    public async IAsyncEnumerable<RunEvent> ResumeAsync(ResumeRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var run = await store.LoadAsync(request.RunId, cancellationToken);
        var events = run is not null && registry.Find(run.Agent) is not null
            ? maf.ResumeAsync(request, cancellationToken)
            : loop.ResumeAsync(request, cancellationToken);
        await foreach (var e in events) yield return e;
    }
}
