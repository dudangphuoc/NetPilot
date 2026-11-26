namespace Copilot.Server.Http;

/// <summary>The two SPAs: Chatbox (wwwroot/chat) and DevTools (wwwroot/devtools). "/" redirects to /chat/, or to
/// /devtools/ on admin.&lt;domain&gt;; routes without a file fall back to the app's index.html.</summary>
public static class DevToolsHosting
{
    public static void UseDevToolsHost(this WebApplication app) => app.Use(async (context, next) =>
    {
        if (context.Request.Path == "/")
        {
            context.Response.Redirect(context.Request.Host.Host.StartsWith("admin.", StringComparison.OrdinalIgnoreCase) ? "/devtools/" : "/chat/");
            return;
        }
        await next();
    });

    public static void MapDevTools(this WebApplication app)
    {
        app.MapFallbackToFile("/devtools/{*path:nonfile}", "devtools/index.html");
        app.MapFallbackToFile("/chat/{*path:nonfile}", "chat/index.html");
    }
}
