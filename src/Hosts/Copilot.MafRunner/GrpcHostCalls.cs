using System.Runtime.CompilerServices;
using Copilot.Contracts.Plugin.V1;
using Copilot.Maf.Sdk.Runner;
using Grpc.Core;
using Grpc.Net.Client;
using Grpc.Net.Client.Web;

namespace Copilot.MafRunner;

/// <summary>The way back to the Copilot host: HostService over gRPC-Web with the shared plugin token.</summary>
public sealed class GrpcHostCalls(Uri host, string token) : IHostCalls
{
    private readonly HostService.HostServiceClient _client = new(GrpcChannel.ForAddress(host, new GrpcChannelOptions
    {
        HttpHandler = new GrpcWebHandler(GrpcWebMode.GrpcWeb, new SocketsHttpHandler()), HttpVersion = System.Net.HttpVersion.Version11, HttpVersionPolicy = HttpVersionPolicy.RequestVersionExact, MaxReceiveMessageSize = 32 * 1024 * 1024,
    }));
    private readonly Metadata _headers = new() { { PluginServiceImpl.TokenHeader, token } };

    public async IAsyncEnumerable<string> CallModelAsync(CallHostModelRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        using var call = _client.CallHostModel(request, _headers, cancellationToken: ct);
        await foreach (var item in call.ResponseStream.ReadAllAsync(ct)) yield return item.UpdateJson;
    }

    public async Task<CallHostToolResponse> CallToolAsync(CallHostToolRequest request, CancellationToken ct) =>
        await _client.CallHostToolAsync(request, _headers, cancellationToken: ct);
}
