using Copilot.Cqrs;
using Copilot.Modules.Tasks.GitHub.Webhooks;
using Microsoft.AspNetCore.Http.Features;

namespace Copilot.Server.Http;

public static class GitHubWebhookEndpoints
{
    public static void MapGitHubWebhook(this IEndpointRouteBuilder app)
    {
        app.MapPost("/hooks/github", (HttpContext http, IMediator mediator) =>
            Guid.TryParse(http.Request.Query["workspace"].ToString(), out var workspace)
                ? ReceiveAsync(http, mediator, workspace, false)
                : Task.FromResult(Results.StatusCode(400)));
        app.MapPost("/api/webhooks/github/app/{workspaceId:guid}", (HttpContext http, IMediator mediator, Guid workspaceId) =>
            ReceiveAsync(http, mediator, workspaceId, true));
        app.MapPost("/api/webhooks/github/global/{globalConnectionId:guid}", (HttpContext http, IMediator mediator, Guid globalConnectionId) =>
            ReceiveAsync(http, (headers, body) => mediator.Send(new ReceiveGlobalGitHubWebhookCommand(headers["X-GitHub-Event"].ToString(),
                headers["X-GitHub-Delivery"].ToString(), headers["X-Hub-Signature-256"].ToString(), body, globalConnectionId), http.RequestAborted).AsTask()));
    }

    private static Task<IResult> ReceiveAsync(HttpContext http, IMediator mediator, Guid workspace, bool appHook) =>
        ReceiveAsync(http, (headers, body) => mediator.Send(new ReceiveGitHubWebhookCommand(headers["X-GitHub-Event"].ToString(),
            headers["X-GitHub-Delivery"].ToString(), headers["X-Hub-Signature-256"].ToString(), body, workspace, appHook), http.RequestAborted).AsTask());

    private static async Task<IResult> ReceiveAsync(HttpContext http, Func<IHeaderDictionary, byte[], Task> send)
    {
        if (http.Request.ContentLength > ReceiveGitHubWebhookCommandHandler.MaxBody) return Results.StatusCode(413);
        if (http.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit) limit.MaxRequestBodySize = ReceiveGitHubWebhookCommandHandler.MaxBody;
        var body = await ReadLimitedAsync(http.Request.Body, ReceiveGitHubWebhookCommandHandler.MaxBody, http.RequestAborted);
        if (body is null) return Results.StatusCode(413);
        try
        {
            await send(http.Request.Headers, body);
            return Results.StatusCode(202);
        }
        catch (UnauthenticatedException) { return Results.StatusCode(401); }
        catch (InvalidArgumentException) { return Results.StatusCode(400); }
    }

    private static async Task<byte[]?> ReadLimitedAsync(Stream source, int max, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        try
        {
            while (await source.ReadAsync(chunk, ct) is var n and > 0)
            {
                if (buffer.Length + n > max) return null;
                buffer.Write(chunk, 0, n);
            }
        }
        catch (BadHttpRequestException e) when (e.StatusCode == StatusCodes.Status413PayloadTooLarge) { return null; }
        return buffer.ToArray();
    }
}
