using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;

namespace Copilot.Channels.Connect;

/// <summary>Per-IP limits on the anonymous auth calls (open sign-up on a public host): Register 5 per hour, Login 30
/// per 10 minutes. Over the limit the call ends with gRPC RESOURCE_EXHAUSTED (reason AUTH_RATE_LIMITED).</summary>
public sealed class AuthRateLimit(RequestDelegate next)
{
    private const string Register = "/copilot.v1.AuthService/Register";
    private const string Login = "/copilot.v1.AuthService/Login";

    private static readonly PartitionedRateLimiter<HttpContext> Limiter = PartitionedRateLimiter.Create<HttpContext, string>(c =>
    {
        var ip = c.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return c.Request.Path.Value == Register
            ? RateLimitPartition.GetFixedWindowLimiter("r:" + ip, _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromHours(1), QueueLimit = 0 })
            : RateLimitPartition.GetFixedWindowLimiter("l:" + ip, _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 });
    });

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value;
        if (path is not (Register or Login)) { await next(context); return; }
        using var lease = Limiter.AttemptAcquire(context);
        if (lease.IsAcquired) { await next(context); return; }
        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = context.Request.ContentType ?? "application/grpc-web+proto";
        context.Response.Headers["grpc-status"] = "8";
        context.Response.Headers["grpc-message"] = "Too many attempts from this address, try again later";
        context.Response.Headers["x-error-reason"] = "AUTH_RATE_LIMITED";
    }
}
