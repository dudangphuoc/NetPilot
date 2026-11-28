using Copilot.Maf.Sdk;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Copilot.Channels.Connect;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Security;
using Copilot.Server;
using Copilot.Server.Http;
using Microsoft.AspNetCore.HttpOverrides;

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
builder.Services.AddSingleton(new AgentDefinition("hello", 1, "trợ lý thử nghiệm của Copilot",
    "Bạn là {{agent}}. Trả lời ngắn gọn bằng tiếng Việt. Khi được hỏi thời tiết hoặc giờ, luôn dùng tool.",
    [], ["get_*"], true, new AgentLimits(MaxSteps: 6)));
builder.Services.AddSingleton(new AgentDefinition(ExpertAgent.Key, 1, "Copilot", "{{> " + ExpertAgent.TemplateKey + "}}", [], [], true,
    new AgentLimits(MaxSteps: 24, ToolTimeoutSeconds: 180), Partials: new Dictionary<string, string> { [ExpertAgent.TemplateKey] = ExpertAgent.Instructions },
    Dynamic: true));
builder.Services.AddSingleton(new ToolPlugin("clock-weather", "Giờ và thời tiết", "Current UTC time and weather by city.", ["get_*"],
    ["time", "clock", "weather", "today", "date", "giờ", "mấy giờ", "múi giờ", "thời tiết", "nhiệt độ", "mưa", "nắng", "hôm nay", "ngày mấy", "now"]));
builder.Services.AddSingleton<ITemplateRenderer, TemplateRenderer>();
builder.Services.AddSingleton<AgentLoop>();
builder.Services.AddSingleton<IAgentEngine>(sp => sp.GetRequiredService<AgentLoop>());
builder.Services.AddCopilotMafAgent("maf-hello", ctx => ctx.ChatClient.AsAIAgent(name: "maf-hello",
    instructions: "Bạn là trợ lý viết bằng Microsoft Agent Framework, chạy trong Copilot. Trả lời ngắn gọn bằng tiếng Việt.", tools: [.. ctx.Tools]), ["get_*"]);
builder.Services.AddCopilotModules(builder.Configuration);
builder.Services.AddCopilotTelemetry(builder.Configuration);
foreach (var module in CopilotModules.All) builder.Services.AddSingleton(module);
var trustProxy = builder.Configuration.GetValue<bool>("Proxy:TrustForwardedHeaders");
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

var app = builder.Build();
if (trustProxy) app.UseForwardedHeaders();
app.UseSpaHosting();
app.UseDefaultFiles();
app.UseStaticFiles(SpaHosting.StaticFiles);
ConnectModule.Map(app);
app.MapHealth();
app.MapFiles();
app.MapSpas();
await app.Services.GetRequiredService<Copilot.Modules.Runs.Recording.RunsMaintenance>().MarkInterruptedAsync(CancellationToken.None);
app.Run();
