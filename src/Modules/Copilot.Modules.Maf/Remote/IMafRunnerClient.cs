using Copilot.Contracts.Plugin.V1;

namespace Copilot.Modules.Maf.Remote;

/// <summary>The MAF runner as the host sees it (gRPC in production, in-process loopback in scenarios).</summary>
public interface IMafRunnerClient
{
    Task<HandshakeResponse> HandshakeAsync(CancellationToken ct);

    Task<ListAgentsResponse> ListRunnerAgentsAsync(CancellationToken ct);

    IAsyncEnumerable<RunAgentResponse> RunAgentAsync(RunAgentRequest request, CancellationToken ct);
}
