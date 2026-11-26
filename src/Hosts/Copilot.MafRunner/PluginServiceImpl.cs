using System.Security.Cryptography;
using System.Text;
using Copilot.Contracts.Plugin.V1;
using Copilot.Maf.Sdk.Runner;
using Grpc.Core;

namespace Copilot.MafRunner;

/// <summary>PluginService of the runner: only the Copilot host (shared plugin token) may call it.</summary>
public sealed class PluginServiceImpl(RunnerCore core, IConfiguration configuration) : PluginService.PluginServiceBase
{
    public const string TokenHeader = "x-copilot-plugin-token";

    public override Task<HandshakeResponse> Handshake(HandshakeRequest request, ServerCallContext context)
    {
        Authorize(context);
        return Task.FromResult(core.Handshake());
    }

    public override Task<ListAgentsResponse> ListAgents(ListAgentsRequest request, ServerCallContext context)
    {
        Authorize(context);
        return Task.FromResult(core.ListAgents());
    }

    public override async Task RunAgent(RunAgentRequest request, IServerStreamWriter<RunAgentResponse> responseStream, ServerCallContext context)
    {
        Authorize(context);
        try
        {
            await foreach (var item in core.RunAsync(request, context.CancellationToken)) await responseStream.WriteAsync(item, context.CancellationToken);
        }
        catch (KeyNotFoundException e) { throw new RpcException(new Status(StatusCode.NotFound, e.Message)); }
    }

    private void Authorize(ServerCallContext context)
    {
        var expected = Encoding.UTF8.GetBytes(configuration["Runner:Token"] ?? "");
        var given = Encoding.UTF8.GetBytes(context.RequestHeaders.GetValue(TokenHeader) ?? "");
        if (expected.Length < 16 || !CryptographicOperations.FixedTimeEquals(expected, given))
            throw new RpcException(new Status(StatusCode.Unauthenticated, "PLUGIN_UNAUTHENTICATED"));
    }
}
