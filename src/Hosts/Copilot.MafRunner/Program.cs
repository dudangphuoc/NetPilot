using Copilot.Maf.Sdk.Runner;
using Copilot.MafRunner;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddGrpc(o => { o.MaxReceiveMessageSize = 32 * 1024 * 1024; o.EnableDetailedErrors = builder.Environment.IsDevelopment(); });
var token = builder.Configuration["Runner:Token"] ?? throw new InvalidOperationException("Runner:Token is not set");
var hostUrl = new Uri(builder.Configuration["Runner:HostUrl"] ?? "http://127.0.0.1:8080/");
builder.Services.AddSingleton<IHostCalls>(new GrpcHostCalls(hostUrl, token));
builder.Services.AddSingleton(sp => new RunnerCore(
    PluginLoader.Load(builder.Configuration["Runner:Plugins"] ?? Path.Combine(AppContext.BaseDirectory, "plugins"), sp.GetRequiredService<ILogger<RunnerCore>>()),
    sp.GetRequiredService<IHostCalls>(), sp));

var app = builder.Build();
app.UseGrpcWeb(new GrpcWebOptions { DefaultEnabled = true });
app.MapGrpcService<PluginServiceImpl>();
app.MapGet("/health/live", () => Results.Text("ok"));
app.Services.GetRequiredService<RunnerCore>();
app.Run();
