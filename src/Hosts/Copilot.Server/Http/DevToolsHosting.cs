namespace Copilot.Server.Http;

/// <summary>SPAs: landing at "/" and "/guide", Chatbox at /chat, DevTools at /devtools (admin.&lt;domain&gt;/ goes
/// there); routes without a file fall back to the app's index.html.</summary>
public static class DevToolsHosting
{
    private static readonly string[] LandingRoutes = ["/", "/guide", "/guide/"];

    public static void UseDevToolsHost(this WebApplication app) => app.Use(async (context, next) =>
    {
        var path = context.Request.Path.Value ?? "/";
        if (!LandingRoutes.Contains(path)) { await next(); return; }
        if (context.Request.Host.Host.StartsWith("admin.", StringComparison.OrdinalIgnoreCase)) { context.Response.Redirect("/devtools/"); return; }
        var landing = app.Environment.WebRootFileProvider.GetFileInfo("landing/index.html");
        if (!landing.Exists) { context.Response.Redirect("/chat/"); return; }
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.Headers.CacheControl = "no-cache";
        await context.Response.SendFileAsync(landing);
    });

    public static void MapDevTools(this WebApplication app)
    {
        app.MapFallbackToFile("/devtools/{*path:nonfile}", "devtools/index.html");
        app.MapFallbackToFile("/chat/{*path:nonfile}", "chat/index.html");
    }
}
