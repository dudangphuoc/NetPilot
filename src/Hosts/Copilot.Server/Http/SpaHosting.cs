namespace Copilot.Server.Http;

/// <summary>SPAs: landing at "/" and "/guide", Chat at /chat, Admin Dashboard at /admin-dashboard (admin. goes
/// there, old /devtools links redirect); routes without a file fall back to the app's index.html.</summary>
public static class SpaHosting
{
    private static readonly string[] LandingRoutes = ["/", "/guide", "/guide/"];

    public static void UseSpaHosting(this WebApplication app) => app.Use(async (context, next) =>
    {
        var path = context.Request.Path.Value ?? "/";
        if (path == "/devtools" || path.StartsWith("/devtools/", StringComparison.Ordinal))
        {
            context.Response.Redirect("/admin-dashboard" + path["/devtools".Length..] + context.Request.QueryString, permanent: true);
            return;
        }
        if (!LandingRoutes.Contains(path)) { await next(); return; }
        if (context.Request.Host.Host.StartsWith("admin.", StringComparison.OrdinalIgnoreCase)) { context.Response.Redirect("/admin-dashboard/"); return; }
        var landing = app.Environment.WebRootFileProvider.GetFileInfo("landing/index.html");
        if (!landing.Exists) { context.Response.Redirect("/chat/"); return; }
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.Headers.CacheControl = "no-cache";
        await context.Response.SendFileAsync(landing);
    });

    public static void MapSpas(this WebApplication app)
    {
        app.MapFallbackToFile("/admin-dashboard/{*path:nonfile}", "admin-dashboard/index.html");
        app.MapFallbackToFile("/chat/{*path:nonfile}", "chat/index.html");
    }
}
