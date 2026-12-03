using Copilot.Cqrs;
using Copilot.Modules.Tasks.Jira.Webhooks;

namespace Copilot.Server.Http;

public static class JiraWebhookEndpoints
{
    public static void MapJiraWebhooks(this IEndpointRouteBuilder app) => app.MapPost("/hooks/jira/{connectionId:guid}",
        async (Guid connectionId, HttpContext http, IMediator mediator) =>
        {
            if (http.Request.ContentLength > ReceiveJiraWebhookCommandHandler.MaxBytes) return Results.StatusCode(413);
            using var buffer = new MemoryStream();
            await http.Request.Body.CopyToAsync(buffer, http.RequestAborted);
            if (buffer.Length > ReceiveJiraWebhookCommandHandler.MaxBytes) return Results.StatusCode(413);
            try
            {
                await mediator.Send(new ReceiveJiraWebhookCommand(connectionId, buffer.ToArray(), http.Request.Headers["X-Hub-Signature"].ToString()),
                    http.RequestAborted);
                return Results.StatusCode(202);
            }
            catch (UnauthenticatedException) { return Results.StatusCode(401); }
            catch (ForbiddenException) { return Results.StatusCode(403); }
        });
}
