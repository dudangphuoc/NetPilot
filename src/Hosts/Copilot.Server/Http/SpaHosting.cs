using Copilot.Modules.Identity.Workspaces;

namespace Copilot.Server.Http;

/// <summary>SPAs: landing at "/" and "/guide" (on Web:LandingHost when set, C-47), Chat at /chat, Admin
/// Dashboard at /admin-dashboard; old /devtools links redirect; other routes fall back to the app index.html.</summary>
public static class SpaHosting
{
    private static readonly string[] LandingRoutes = ["/", "/guide", "/guide/"];
    private static readonly string[] AppPrefixes = ["/chat", "/admin-dashboard"];

    public static void UseSpaHosting(this WebApplication app)
    {
        var landingHost = Host(app.Configuration["Web:LandingHost"]);
        var hosts = WorkspaceHosts.From(app.Configuration);
        app.Use(async (context, next) =>
        {
            var path = context.Request.Path.Value ?? "/";
            var query = context.Request.QueryString.Value ?? "";
            var host = context.Request.Host.Host.ToLowerInvariant();
            if (path == "/devtools" || path.StartsWith("/devtools/", StringComparison.Ordinal))
            {
                context.Response.Redirect("/admin-dashboard" + path["/devtools".Length..] + query, permanent: true);
                return;
            }
            var onLanding = landingHost.Length > 0 && host == landingHost;
            if (onLanding && hosts.BaseDomain.Length > 0 && AppPrefixes.Any(p => path == p || path.StartsWith(p + "/", StringComparison.Ordinal)))
            {
                context.Response.Redirect($"https://{hosts.BaseDomain}{path}{query}");
                return;
            }
            if (!LandingRoutes.Contains(path)) { await next(); return; }
            if (host.StartsWith("admin.", StringComparison.Ordinal)) { context.Response.Redirect("/admin-dashboard/"); return; }
            if (landingHost.Length > 0 && !onLanding)
            {
                var workspace = path == "/" && hosts.SlugFor(host) != WorkspaceHosts.Main;
                context.Response.Redirect(workspace ? "/chat/" : $"https://{landingHost}{path}{query}");
                return;
            }
            var landing = app.Environment.WebRootFileProvider.GetFileInfo("landing/index.html");
            if (!landing.Exists) { context.Response.Redirect("/chat/"); return; }
            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.Headers.CacheControl = "no-cache";
            await context.Response.SendFileAsync(landing);
        });
    }

    /// <summary>index.html is always revalidated, so a deploy reaches open browsers at once; hashed assets stay
    /// cacheable.</summary>
    public static readonly StaticFileOptions StaticFiles = new()
    {
        OnPrepareResponse = c =>
        {
            if (c.File.Name == "index.html") c.Context.Response.Headers.CacheControl = "no-cache";
        },
    };

    public static void MapSpas(this WebApplication app)
    {
        app.MapFallbackToFile("/admin-dashboard/{*path:nonfile}", "admin-dashboard/index.html", StaticFiles);
        app.MapFallbackToFile("/chat/{*path:nonfile}", "chat/index.html", StaticFiles);
    }

    private static string Host(string? value) => (value ?? "").Trim().TrimEnd('.').ToLowerInvariant();
}
