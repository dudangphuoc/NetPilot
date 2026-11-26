using System.Runtime.CompilerServices;
using Copilot.Contracts.Plugin.V1;
using Copilot.Maf.Sdk.Runner;
using Copilot.Modules.Maf.Remote;

namespace Copilot.Scenarios;

/// <summary>The runner's calls back to the host, made in-process.</summary>
public sealed class LoopbackHost(Func<PluginHostCore> host) : IHostCalls
{
    public async IAsyncEnumerable<string> CallModelAsync(CallHostModelRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        await foreach (var json in host().CallModelAsync(request, ct)) yield return json;
    }

    public Task<CallHostToolResponse> CallToolAsync(CallHostToolRequest request, CancellationToken ct) => host().CallToolAsync(request, ct);
}
