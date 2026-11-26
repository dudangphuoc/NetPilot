using System.Security.Cryptography;
using System.Text;
using Copilot.Contracts.Plugin.V1;
using Copilot.Modules.Maf.Remote;
using Grpc.Core;
using Microsoft.Extensions.Configuration;

namespace Copilot.Channels.Connect;

/// <summary>HostService for the MAF runner (C-30): needs the shared plugin token (Maf:Runner:Token) and a live per-pass
/// call token; model and tool calls run with that run's governed chat client and tools.</summary>
public sealed class PluginHostGrpcService(PluginHostCore core, IConfiguration configuration) : HostService.HostServiceBase
{
    public override async Task CallHostModel(CallHostModelRequest request, IServerStreamWriter<CallHostModelResponse> responseStream, ServerCallContext context)
    {
        Authorize(context);
        try
        {
            await foreach (var json in core.CallModelAsync(request, context.CancellationToken))
                await responseStream.WriteAsync(new CallHostModelResponse { UpdateJson = json }, context.CancellationToken);
        }
        catch (UnauthorizedAccessException e) { throw new RpcException(new Status(StatusCode.PermissionDenied, e.Message)); }
    }

    public override async Task<CallHostToolResponse> CallHostTool(CallHostToolRequest request, ServerCallContext context)
    {
        Authorize(context);
        try { return await core.CallToolAsync(request, context.CancellationToken); }
        catch (UnauthorizedAccessException e) { throw new RpcException(new Status(StatusCode.PermissionDenied, e.Message)); }
    }

    private void Authorize(ServerCallContext context)
    {
        var expected = Encoding.UTF8.GetBytes(configuration["Maf:Runner:Token"] ?? "");
        var given = Encoding.UTF8.GetBytes(context.RequestHeaders.GetValue(GrpcMafRunnerClient.TokenHeader) ?? "");
        if (expected.Length < 16 || !CryptographicOperations.FixedTimeEquals(expected, given))
            throw new RpcException(new Status(StatusCode.Unauthenticated, "PLUGIN_UNAUTHENTICATED"));
    }
}
