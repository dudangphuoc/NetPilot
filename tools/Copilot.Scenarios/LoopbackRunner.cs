using System.Runtime.CompilerServices;
using Copilot.Contracts.Plugin.V1;
using Copilot.Maf.Sdk.Runner;
using Copilot.Modules.Maf.Remote;

namespace Copilot.Scenarios;

public sealed class LoopbackRunner(Func<RunnerCore> core) : IMafRunnerClient
{
    public Task<HandshakeResponse> HandshakeAsync(CancellationToken ct) => Task.FromResult(core().Handshake());

    public Task<ListAgentsResponse> ListRunnerAgentsAsync(CancellationToken ct) => Task.FromResult(core().ListAgents());

    public IAsyncEnumerable<RunAgentResponse> RunAgentAsync(RunAgentRequest request, CancellationToken ct) => core().RunAsync(request, ct);
}
