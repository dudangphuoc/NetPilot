using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Sessions;
using Microsoft.AspNetCore.Http;

namespace Copilot.Channels.Connect;

/// <summary>Signs the request in from the API key or the session cookie; access checks happen in the
/// pipeline.</summary>
public sealed class BearerAuthenticationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, RequestAuthenticator authenticator)
    {
        var request = context.Request;
        var credentials = new RequestCredentials(
            request.Headers.Authorization.ToString() is { Length: > 0 } h ? h : null,
            request.Cookies[SessionPolicy.CookieName],
            SameOrigin(request));
        await authenticator.AuthenticateAsync(credentials, context.RequestAborted);
        await next(context);
    }

    private static bool SameOrigin(HttpRequest request)
    {
        var origin = request.Headers.Origin.ToString();
        return origin.Length == 0
            || (Uri.TryCreate(origin, UriKind.Absolute, out var o) && string.Equals(o.Authority, request.Host.Value, StringComparison.OrdinalIgnoreCase));
    }
}
