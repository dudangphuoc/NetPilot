using Copilot.Channels.Connect;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Security;
using Copilot.Server.Http;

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
builder.Services.AddSingleton<IAgentCatalog, InMemoryAgentCatalog>();
builder.Services.AddSingleton<IRunStore, InMemoryRunStore>();
builder.Services.AddSingleton<ITemplateRenderer, TemplateRenderer>();
builder.Services.AddSingleton<ToolCatalog>();
builder.Services.AddSingleton<IAgentRunner, AgentLoop>();
builder.Services.AddCopilotModules(builder.Configuration);

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
ConnectModule.Map(app);
app.MapHealth();
app.Run();
