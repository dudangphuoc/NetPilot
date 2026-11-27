using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;

namespace Copilot.Channels.Connect;

/// <summary>Per-IP limits on anonymous auth calls: sign-up and mail-sending calls 5/hour each, Login and links 30 per
/// 10 minutes. Over the limit: gRPC RESOURCE_EXHAUSTED, reason AUTH_RATE_LIMITED.</summary>
public sealed class AuthRateLimit(RequestDelegate next)
{
    private const string Prefix = "/copilot.v1.AuthService/";
    private static readonly string[] Hourly = ["Register", "RequestPasswordReset", "ResendVerification"];
    private static readonly string[] Frequent = ["Login", "ResetPassword", "VerifyEmail"];

    private static readonly PartitionedRateLimiter<HttpContext> Limiter = PartitionedRateLimiter.Create<HttpContext, string>(c =>
    {
        var ip = c.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var method = Method(c.Request.Path.Value);
        return Hourly.Contains(method)
            ? RateLimitPartition.GetFixedWindowLimiter(method + ":" + ip, _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromHours(1), QueueLimit = 0 })
            : RateLimitPartition.GetFixedWindowLimiter("l:" + ip, _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 });
    });

    public async Task InvokeAsync(HttpContext context)
    {
        var method = Method(context.Request.Path.Value);
        if (!Hourly.Contains(method) && !Frequent.Contains(method)) { await next(context); return; }
        using var lease = Limiter.AttemptAcquire(context);
        if (lease.IsAcquired) { await next(context); return; }
        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = context.Request.ContentType ?? "application/grpc-web+proto";
        context.Response.Headers["grpc-status"] = "8";
        context.Response.Headers["grpc-message"] = "Too many attempts from this address, try again later";
        context.Response.Headers["x-error-reason"] = "AUTH_RATE_LIMITED";
    }

    private static string Method(string? path) => path is not null && path.StartsWith(Prefix, StringComparison.Ordinal) ? path[Prefix.Length..] : "";
}
