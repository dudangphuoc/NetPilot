using Copilot.Channels.Connect;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Security;
using Copilot.Server;
using Copilot.Server.Http;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.AI;

var builder = WebApplication.CreateSlimBuilder(args);
builder.Host.UseDefaultServiceProvider(o =>
{
    o.ValidateOnBuild = true;
    o.ValidateScopes = true;
});
builder.Services.AddCopilotData(builder.Configuration.GetConnectionString("Copilot")
    ?? throw new InvalidOperationException("ConnectionStrings:Copilot is not set"));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSampleAgents(builder.Configuration);
builder.Services.AddSingleton(new AgentDefinition(ExpertAgent.Key, 1, "Copilot", "{{> " + ExpertAgent.TemplateKey + "}}", [], [], true,
    new AgentLimits(MaxSteps: 24, ToolTimeoutSeconds: 180), Partials: new Dictionary<string, string> { [ExpertAgent.TemplateKey] = ExpertAgent.Instructions },
    Dynamic: true));
builder.Services.AddSingleton<ITemplateRenderer, TemplateRenderer>();
builder.Services.AddSingleton(sp => new AgentLoop(sp.GetRequiredService<IChatClient>(), sp.GetRequiredService<IAgentCatalog>(), sp.GetRequiredService<ToolCatalog>(),
    sp.GetServices<IToolMiddleware>(), sp.GetServices<IRunMiddleware>(), sp.GetRequiredService<IRunStore>(), sp.GetRequiredService<ITemplateRenderer>(),
    sp.GetRequiredService<IClock>(), sp.GetService<IRunEnvironments>(), sp.GetService<IRunContextSource>()));
builder.Services.AddSingleton<IAgentEngine>(sp => sp.GetRequiredService<AgentLoop>());
builder.Services.AddCopilotModules(builder.Configuration);
builder.Services.AddCopilotTelemetry(builder.Configuration);
foreach (var module in CopilotModules.All) builder.Services.AddSingleton(module);
var trustProxy = builder.Configuration.GetValue<bool>("Proxy:TrustForwardedHeaders");
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
    foreach (var cidr in (builder.Configuration["Proxy:KnownNetworks"] ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        o.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(cidr));
});
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(PublicEndpoints.RateLimitPolicy, ctx => RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString() ?? "-",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();
if (trustProxy) app.UseForwardedHeaders();
app.UseSpaHosting();
app.UseDefaultFiles();
app.UseStaticFiles(SpaHosting.StaticFiles);
app.UseRateLimiter();
ConnectModule.Map(app);
app.MapHealth();
app.MapFiles();
app.MapGitHubWebhook();
app.MapJiraWebhooks();
app.MapPublic();
app.MapPublicFiles();
app.MapSpas();
await app.Services.GetRequiredService<Copilot.Modules.Runs.Recording.RunsMaintenance>().MarkInterruptedAsync(CancellationToken.None);
app.Run();
