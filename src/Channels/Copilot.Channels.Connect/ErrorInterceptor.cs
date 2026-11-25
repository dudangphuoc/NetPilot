using Copilot.Cqrs;
using Grpc.Core;
using Grpc.Core.Interceptors;

namespace Copilot.Channels.Connect;

/// <summary>Maps typed AppExceptions to gRPC status codes with the reason in trailer "x-error-reason" (20/07
/// §3).</summary>
public sealed class ErrorInterceptor : Interceptor
{
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(TRequest request, ServerCallContext context, UnaryServerMethod<TRequest, TResponse> continuation)
    {
        try { return await continuation(request, context); }
        catch (AppException e) { throw ToRpc(e); }
    }

    public override async Task ServerStreamingServerHandler<TRequest, TResponse>(TRequest request, IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context, ServerStreamingServerMethod<TRequest, TResponse> continuation)
    {
        try { await continuation(request, responseStream, context); }
        catch (AppException e) { throw ToRpc(e); }
    }

    public static RpcException ToRpc(AppException e)
    {
        var code = e switch
        {
            NotFoundException => StatusCode.NotFound,
            ConflictException => StatusCode.AlreadyExists,
            ForbiddenException => StatusCode.PermissionDenied,
            UnauthenticatedException => StatusCode.Unauthenticated,
            ValidationException or InvalidArgumentException => StatusCode.InvalidArgument,
            ConcurrencyConflictException => StatusCode.Aborted,
            ResourceExhaustedException => StatusCode.ResourceExhausted,
            PreconditionException => StatusCode.FailedPrecondition,
            UnavailableException => StatusCode.Unavailable,
            _ => StatusCode.Internal,
        };
        var trailers = new Metadata { { "x-error-reason", e.Reason } };
        foreach (var (k, v) in e.Metadata) trailers.Add("x-error-field-" + k.ToLowerInvariant().Replace('_', '-'), Uri.EscapeDataString(v));
        return new RpcException(new Status(code, e.Message), trailers);
    }
}
