using System.Buffers;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Jira.Webhooks;

namespace Copilot.Server.Http;

public static class JiraWebhookEndpoints
{
    public static void MapJiraWebhooks(this IEndpointRouteBuilder app) => app.MapPost("/hooks/jira/{connectionId:guid}",
        async (Guid connectionId, HttpContext http, IMediator mediator) =>
        {
            if (http.Request.ContentLength > ReceiveJiraWebhookCommandHandler.MaxBytes) return Results.StatusCode(413);
            if (await ReadAsync(http.Request.Body, ReceiveJiraWebhookCommandHandler.MaxBytes, http.RequestAborted) is not { } body) return Results.StatusCode(413);
            try
            {
                await mediator.Send(new ReceiveJiraWebhookCommand(connectionId, body, http.Request.Headers["X-Hub-Signature"].ToString()), http.RequestAborted);
                return Results.StatusCode(202);
            }
            catch (UnauthenticatedException) { return Results.StatusCode(401); }
            catch (ForbiddenException) { return Results.StatusCode(403); }
        });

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
