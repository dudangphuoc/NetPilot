using Copilot.Harness;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: HarnessModule(typeof(Copilot.Channels.Connect.ConnectModule), "connect", ModuleLayer.Channels)]

namespace Copilot.Channels.Connect;

public sealed class ConnectModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<ServiceChecks>();
        services.AddSingleton<FlowStats>();
        services.AddGrpc(o =>
        {
            o.Interceptors.Add<ErrorInterceptor>();
            o.MaxReceiveMessageSize = 27 * 1024 * 1024;
        });
    }

    public static void Map(WebApplication app)
    {
        app.UseMiddleware<AuthRateLimit>();
        app.UseMiddleware<BearerAuthenticationMiddleware>();
        app.UseGrpcWeb(new GrpcWebOptions { DefaultEnabled = true });
        app.MapGrpcService<ChatGrpcService>();
        app.MapGrpcService<IdentityGrpcService>();
        app.MapGrpcService<AuthGrpcService>();
        app.MapGrpcService<ProvidersGrpcService>();
        app.MapGrpcService<AgentsGrpcService>();
        app.MapGrpcService<ToolsGrpcService>();
        app.MapGrpcService<RunsGrpcService>();
        app.MapGrpcService<GovernanceGrpcService>();
        app.MapGrpcService<ThreadsGrpcService>();
        app.MapGrpcService<OpsGrpcService>();
        app.MapGrpcService<FilesGrpcService>();
        app.MapGrpcService<EvalsGrpcService>();
        app.MapGrpcService<TasksGrpcService>();
        app.MapGrpcService<TasksAccessGrpcService>();
        app.MapGrpcService<TasksDetailGrpcService>();
        app.MapGrpcService<TasksHistoryGrpcService>();
        app.MapGrpcService<TasksReportsGrpcService>();
        app.MapGrpcService<TasksGitHubGrpcService>();
        app.MapGrpcService<TasksJiraGrpcService>();
        app.MapGrpcService<TasksQualityGrpcService>();
        app.MapGrpcService<TasksPortfolioGrpcService>();
        app.MapGrpcService<KnowledgeGrpcService>();
        app.MapGrpcService<ContextGrpcService>();
        Mcp.McpEndpoint.MapMcp(app);
        Mcp.McpOAuthEndpoint.MapMcpOAuth(app);
        if (app.Configuration["Maf:Runner:Token"] is { Length: >= 16 }) app.MapGrpcService<PluginHostGrpcService>();
    }
}
