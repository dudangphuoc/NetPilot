using Copilot.Cqrs;
using Copilot.Modules.Files.Commands;

namespace Copilot.Server.Http;

/// <summary>GET /files/{id}: the caller's file (cookie or API key). Only raster images render inline; the rest
/// downloads, with nosniff and a sandbox CSP so uploaded HTML/SVG never runs on this origin.</summary>
public static class FileEndpoints
{
    private static readonly string[] Inline = ["image/png", "image/jpeg", "image/webp", "image/gif"];

    public static void MapFiles(this IEndpointRouteBuilder app) => app.MapGet("/files/{id:guid}", async (Guid id, HttpContext http, IMediator mediator) =>
    {
        try
        {
            var file = await mediator.Query(new GetFileQuery(id), http.RequestAborted);
            http.Response.Headers.XContentTypeOptions = "nosniff";
            http.Response.Headers.ContentSecurityPolicy = "sandbox; default-src 'none'";
            http.Response.Headers.CacheControl = "private, max-age=300";
            var inline = Inline.Contains(file.MediaType);
            return Results.File(file.Content, inline ? file.MediaType : "application/octet-stream", inline ? null : file.Name);
        }
        catch (UnauthenticatedException) { return Results.StatusCode(401); }
        catch (NotFoundException) { return Results.NotFound(); }
    });
}
