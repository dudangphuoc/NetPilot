using Copilot.Contracts.Plugin.V1;

namespace Copilot.Maf.Sdk.Runner;

public interface IHostCalls
{
    IAsyncEnumerable<string> CallModelAsync(CallHostModelRequest request, CancellationToken ct);

    Task<CallHostToolResponse> CallToolAsync(CallHostToolRequest request, CancellationToken ct);
}
