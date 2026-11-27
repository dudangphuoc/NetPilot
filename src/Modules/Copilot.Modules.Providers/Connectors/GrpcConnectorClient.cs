using System.Runtime.CompilerServices;
using Copilot.Contracts.Connector.V1;
using Grpc.Core;
using Grpc.Net.Client;
using Grpc.Net.Client.Web;

namespace Copilot.Modules.Providers.Connectors;

/// <summary>gRPC-Web client of the sidecar's ConnectorService on loopback, with the plugin token.</summary>
public sealed class GrpcConnectorClient : IConnectorClient, IDisposable
{
    private readonly GrpcChannel _channel;
    private readonly ConnectorService.ConnectorServiceClient _client;
    private readonly Metadata _headers;

    public GrpcConnectorClient(Uri url, string token)
    {
        _channel = GrpcChannel.ForAddress(url, new GrpcChannelOptions
        {
            HttpHandler = new GrpcWebHandler(GrpcWebMode.GrpcWeb, new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) }),
            HttpVersion = System.Net.HttpVersion.Version11, HttpVersionPolicy = HttpVersionPolicy.RequestVersionExact,
        });
        _client = new ConnectorService.ConnectorServiceClient(_channel);
        _headers = new Metadata { { "x-copilot-plugin-token", token } };
    }

    public async IAsyncEnumerable<ChatResponse> ChatAsync(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        using var call = _client.Chat(request, _headers, cancellationToken: ct);
        await foreach (var item in call.ResponseStream.ReadAllAsync(ct)) yield return item;
    }

    public void Dispose() => _channel.Dispose();
}
