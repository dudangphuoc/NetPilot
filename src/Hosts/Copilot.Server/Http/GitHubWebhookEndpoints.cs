using Copilot.Cqrs;
using Copilot.Modules.Tasks.GitHub.Webhooks;

namespace Copilot.Server.Http;

public static class GitHubWebhookEndpoints
{
    public static void MapGitHubWebhook(this IEndpointRouteBuilder app) => app.MapPost("/hooks/github", async (HttpContext http, IMediator mediator) =>
    {
        if (http.Request.ContentLength > ReceiveGitHubWebhookCommandHandler.MaxBody) return Results.StatusCode(413);
        using var buffer = new MemoryStream();
        await http.Request.Body.CopyToAsync(buffer, http.RequestAborted);
        if (buffer.Length > ReceiveGitHubWebhookCommandHandler.MaxBody) return Results.StatusCode(413);
        var headers = http.Request.Headers;
        try
        {
            await mediator.Send(new ReceiveGitHubWebhookCommand(headers["X-GitHub-Event"].ToString(), headers["X-GitHub-Delivery"].ToString(),
                headers["X-Hub-Signature-256"].ToString(), buffer.ToArray()), http.RequestAborted);
            return Results.StatusCode(202);
        }
        catch (UnauthenticatedException) { return Results.StatusCode(401); }
        catch (InvalidArgumentException) { return Results.StatusCode(400); }
    });
}
