namespace Copilot.Server.Http;

/// <summary>DevTools SPA (web/apps/devtools → wwwroot/devtools): admin.&lt;domain&gt;/ redirects to /devtools/; routes
/// without a file fall back to its index.html.</summary>
public static class DevToolsHosting
{
    public static void UseDevToolsHost(this WebApplication app) => app.Use(async (context, next) =>
    {
        if (context.Request.Path == "/" && context.Request.Host.Host.StartsWith("admin.", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.Redirect("/devtools/");
            return;
        }
        await next();
    });

    public static void MapDevTools(this WebApplication app) => app.MapFallbackToFile("/devtools/{*path:nonfile}", "devtools/index.html");
}
