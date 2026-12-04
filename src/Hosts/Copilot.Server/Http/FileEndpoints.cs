using Copilot.Cqrs;
using Copilot.Modules.Files.Commands;
using Copilot.Modules.Files.Persistence;
using Copilot.Modules.Tasks.Attachments;

namespace Copilot.Server.Http;

public static class FileEndpoints
{
    private static readonly string[] Inline = ["image/png", "image/jpeg", "image/webp", "image/gif"];

    public static void MapFiles(this IEndpointRouteBuilder app) => app.MapGet("/files/{id:guid}", async (Guid id, HttpContext http, IMediator mediator) =>
    {
        try
        {
            return Send(http, await LoadAsync(mediator, id, http.RequestAborted), "private, max-age=300");
        }
        catch (UnauthenticatedException) { return Results.StatusCode(401); }
        catch (NotFoundException) { return Results.NotFound(); }
        catch (ForbiddenException) { return Results.NotFound(); }
    });

    public static IResult Send(HttpContext http, FileContentRow file, string cache)
    {
        http.Response.Headers.XContentTypeOptions = "nosniff";
        http.Response.Headers.ContentSecurityPolicy = "sandbox; default-src 'none'";
        http.Response.Headers.CacheControl = cache;
        var inline = Inline.Contains(file.MediaType);
        return Results.File(file.Content, inline ? file.MediaType : "application/octet-stream", inline ? null : file.Name);
    }

    private static async Task<FileContentRow> LoadAsync(IMediator mediator, Guid id, CancellationToken ct)
    {
        try
        {
            return await mediator.Query(new GetFileQuery(id), ct);
        }
        catch (NotFoundException)
        {
            return await mediator.Query(new GetTaskAttachmentFileQuery(id), ct);
        }
    }
}
