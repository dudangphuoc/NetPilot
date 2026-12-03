using Copilot.Data;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Tasks.Public;

namespace Copilot.Server.Http;

public static class PublicFileEndpoints
{
    public static void MapPublicFiles(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/public/p/{slug}/files/{fileId:guid}", async (string slug, Guid fileId, HttpContext http, IReadSession db, FileStore files) =>
            await PublicFiles.FileAsync(db, files, slug, fileId, http.RequestAborted) is { } file
                ? FileEndpoints.Send(http, file, "no-store")
                : Results.NotFound())
        .RequireRateLimiting(PublicEndpoints.RateLimitPolicy);
}
