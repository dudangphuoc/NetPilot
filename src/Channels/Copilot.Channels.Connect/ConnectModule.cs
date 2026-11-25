using Copilot.Harness;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: HarnessModule(typeof(Copilot.Channels.Connect.ConnectModule), "connect", ModuleLayer.Channels)]

namespace Copilot.Channels.Connect;

/// <summary>Channel connect: every proto service over gRPC + gRPC-Web (C-10).</summary>
public sealed class ConnectModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration) => services.AddGrpc();

    public static void Map(WebApplication app)
    {
        app.UseGrpcWeb(new GrpcWebOptions { DefaultEnabled = true });
        app.MapGrpcService<ChatGrpcService>();
    }
}
