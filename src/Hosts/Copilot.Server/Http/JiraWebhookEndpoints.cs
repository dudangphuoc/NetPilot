using System.Buffers;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Jira.Webhooks;

namespace Copilot.Server.Http;

public static class JiraWebhookEndpoints
{
    public static void MapJiraWebhooks(this IEndpointRouteBuilder app)
    {
        app.MapPost("/hooks/jira/{connectionId:guid}", (Guid connectionId, HttpContext http, IMediator mediator) =>
            ReceiveAsync(http, body => mediator.Send(new ReceiveJiraWebhookCommand(connectionId, body, Signature(http)), http.RequestAborted).AsTask()));
        app.MapPost("/hooks/jira/global/{globalConnectionId:guid}", (Guid globalConnectionId, HttpContext http, IMediator mediator) =>
            ReceiveAsync(http, body => mediator.Send(new ReceiveGlobalJiraWebhookCommand(globalConnectionId, body, Signature(http)), http.RequestAborted).AsTask()));
    }

    private static string Signature(HttpContext http) => http.Request.Headers["X-Hub-Signature"].ToString();

    private static async Task<IResult> ReceiveAsync(HttpContext http, Func<byte[], Task> send)
    {
        if (http.Request.ContentLength > ReceiveJiraWebhookCommandHandler.MaxBytes) return Results.StatusCode(413);
        if (await ReadAsync(http.Request.Body, ReceiveJiraWebhookCommandHandler.MaxBytes, http.RequestAborted) is not { } body) return Results.StatusCode(413);
        try
        {
            await send(body);
            return Results.StatusCode(202);
        }
        catch (UnauthenticatedException) { return Results.StatusCode(401); }
        catch (ForbiddenException) { return Results.StatusCode(403); }
    }

    private static async Task<byte[]?> ReadAsync(Stream body, int max, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        var chunk = ArrayPool<byte>.Shared.Rent(16 * 1024);
        try
        {
            for (int read; (read = await body.ReadAsync(chunk, ct)) > 0;)
            {
                if (buffer.Length + read > max) return null;
                buffer.Write(chunk, 0, read);
            }
            return buffer.ToArray();
        }
        finally { ArrayPool<byte>.Shared.Return(chunk); }
    }
}
