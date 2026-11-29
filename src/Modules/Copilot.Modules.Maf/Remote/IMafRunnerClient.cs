using Copilot.Contracts.Plugin.V1;

namespace Copilot.Modules.Maf.Remote;

public interface IMafRunnerClient
{
    Task<HandshakeResponse> HandshakeAsync(CancellationToken ct);

    Task<ListAgentsResponse> ListRunnerAgentsAsync(CancellationToken ct);

    IAsyncEnumerable<RunAgentResponse> RunAgentAsync(RunAgentRequest request, CancellationToken ct);
}
