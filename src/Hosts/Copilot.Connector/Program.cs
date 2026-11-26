using Copilot.Connector;

var builder = WebApplication.CreateSlimBuilder(args);
builder.Services.AddGrpc(o => o.EnableDetailedErrors = true);
builder.Services.AddSingleton(new ConnectorSettings(
    builder.Configuration["Connector:Token"] ?? throw new InvalidOperationException("Connector:Token is not set"),
    builder.Configuration["Connector:Home"] ?? Path.Combine(Path.GetTempPath(), "copilot-connector")));
builder.Services.AddSingleton<CopilotRuntime>();

var app = builder.Build();
app.UseGrpcWeb(new GrpcWebOptions { DefaultEnabled = true });
app.MapGrpcService<ConnectorServiceImpl>();
app.MapGet("/health/live", () => Results.Text("ok"));
await app.Services.GetRequiredService<CopilotRuntime>().StartAsync(app.Lifetime.ApplicationStopping);
app.Run();
