using Copilot.Harness;
using Copilot.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Copilot.Modules.Tools.Generated;
using Copilot.Modules.Tools.Mcp;

[assembly: HarnessModule(typeof(Copilot.Modules.Tools.ToolsModule), "tools", ModuleLayer.Foundation)]

namespace Copilot.Modules.Tools;

/// <summary>Module tools (H04): built-in tools, workspace MCP servers over HTTP (`name__tool`), tool catalog and
/// test.</summary>
public sealed class ToolsModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<AITool>(sp => SampleTools.Weather());
        services.AddSingleton<AITool>(sp => SampleTools.Clock(sp.GetRequiredService<IClock>()));
        services.TryAddSingleton(SecretBox.Parse(configuration["Security:SecretKeys"]));
        services.TryAddSingleton(new McpHttp(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) }));
        services.AddSingleton(new McpUrlGuard(configuration["Tools:Mcp:AllowPrivateNetworks"] == "true"));
        services.AddSingleton<McpConnections>();
        services.AddSingleton<IToolSource, McpToolSource>();
        services.TryAddSingleton<ToolCatalog>(sp => new ToolCatalog(sp.GetServices<AITool>(), sp.GetServices<IToolSource>(), sp.GetServices<ToolPlugin>()));
        services.AddGeneratedHandlers();
    }
}
