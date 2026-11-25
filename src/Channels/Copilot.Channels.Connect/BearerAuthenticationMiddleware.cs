using Copilot.Modules.Identity.Keys;
using Microsoft.AspNetCore.Http;

namespace Copilot.Channels.Connect;

/// <summary>Signs the request in from "Authorization: Bearer cpk_…"; access checks happen in the request
/// pipeline.</summary>
public sealed class BearerAuthenticationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ApiKeyAuthenticator authenticator)
    {
        await authenticator.AuthenticateAsync(context.Request.Headers.Authorization.ToString() is { Length: > 0 } h ? h : null, context.RequestAborted);
        await next(context);
    }
}
