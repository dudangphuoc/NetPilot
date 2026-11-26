using Copilot.Contracts.Plugin.V1;

namespace Copilot.Maf.Sdk.Runner;

/// <summary>The runner's way back to the Copilot host (HostService over gRPC, or a loopback in tests).</summary>
public interface IHostCalls
{
    IAsyncEnumerable<string> CallModelAsync(CallHostModelRequest request, CancellationToken ct);

    Task<CallHostToolResponse> CallToolAsync(CallHostToolRequest request, CancellationToken ct);
}
