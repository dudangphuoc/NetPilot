using Copilot.Harness;

namespace Copilot.Server.Http;

/// <summary>Liveness and the compiled-in module table.</summary>
public static class HealthEndpoints
{
    public static void MapHealth(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health/live", () => Results.Text("ok"));
        app.MapGet("/health/modules", () => Results.Text(string.Join('\n', CopilotModules.All.Select(m => $"{m.Layer} {m.Key} {m.Assembly}"))));
    }
}
