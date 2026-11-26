using System.Runtime.CompilerServices;
using Copilot.Contracts.Plugin.V1;
using Grpc.Core;
using Grpc.Net.Client;
using Grpc.Net.Client.Web;

namespace Copilot.Modules.Maf.Remote;

/// <summary>gRPC-Web client of the runner's PluginService; every call carries the shared plugin token.</summary>
public sealed class GrpcMafRunnerClient : IMafRunnerClient, IDisposable
{
    public const string TokenHeader = "x-copilot-plugin-token";
    private readonly GrpcChannel _channel;
    private readonly PluginService.PluginServiceClient _client;
    private readonly Metadata _headers;

    public GrpcMafRunnerClient(Uri url, string token)
    {
        _channel = GrpcChannel.ForAddress(url, new GrpcChannelOptions
        {
            HttpHandler = new GrpcWebHandler(GrpcWebMode.GrpcWeb, new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) }), HttpVersion = System.Net.HttpVersion.Version11, HttpVersionPolicy = HttpVersionPolicy.RequestVersionExact,
            MaxReceiveMessageSize = 32 * 1024 * 1024, MaxSendMessageSize = 32 * 1024 * 1024,
        });
        _client = new PluginService.PluginServiceClient(_channel);
        _headers = new Metadata { { TokenHeader, token } };
    }

    public async Task<HandshakeResponse> HandshakeAsync(CancellationToken ct) =>
        await _client.HandshakeAsync(new HandshakeRequest { HostVersion = "copilot" }, _headers, cancellationToken: ct);

    public async Task<ListAgentsResponse> ListRunnerAgentsAsync(CancellationToken ct) => await _client.ListAgentsAsync(new ListAgentsRequest(), _headers, cancellationToken: ct);

    public async IAsyncEnumerable<RunAgentResponse> RunAgentAsync(RunAgentRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        using var call = _client.RunAgent(request, _headers, cancellationToken: ct);
        await foreach (var item in call.ResponseStream.ReadAllAsync(ct)) yield return item;
    }

    public void Dispose() => _channel.Dispose();
}
