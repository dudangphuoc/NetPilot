using System.Runtime.CompilerServices;
using Copilot.Contracts.Plugin.V1;
using Copilot.Maf.Sdk.Runner;
using Copilot.Modules.Maf.Remote;

namespace Copilot.Scenarios;

/// <summary>The MAF runner without the network: host → RunnerCore → (HostCalls) → PluginHostCore, so the scenarios
/// exercise exactly the runner and host logic that production runs over gRPC.</summary>
public sealed class LoopbackRunner(Func<RunnerCore> core) : IMafRunnerClient
{
    public Task<HandshakeResponse> HandshakeAsync(CancellationToken ct) => Task.FromResult(core().Handshake());

    public Task<ListAgentsResponse> ListRunnerAgentsAsync(CancellationToken ct) => Task.FromResult(core().ListAgents());

    public IAsyncEnumerable<RunAgentResponse> RunAgentAsync(RunAgentRequest request, CancellationToken ct) => core().RunAsync(request, ct);
}
