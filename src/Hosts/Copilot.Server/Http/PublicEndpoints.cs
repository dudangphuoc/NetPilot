using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Public;
using Copilot.Modules.Tasks.Reports.Rendering;
using Copilot.Security;

namespace Copilot.Server.Http;

public static class PublicEndpoints
{
    public const string RateLimitPolicy = "public";

    public static void MapPublic(this IEndpointRouteBuilder app)
    {
        var p = app.MapGroup("/api/public/p/{slug}").RequireRateLimiting(RateLimitPolicy).AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            return await next(context);
        });
        app.MapGet("/api/public/projects", async (HttpContext http, IReadSession db, CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            return Results.Json(await db.PublicDirectoryAsync(ct), PublicJson.Default.ListPublicDirectoryEntry);
        }).RequireRateLimiting(RateLimitPolicy);
        app.MapGet("/api/public/locate/{projectId:guid}/{itemId:guid}", async (Guid projectId, Guid itemId, HttpContext http, IReadSession db, CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            return await db.PublicLocateAsync(projectId, itemId, ct) is { } at ? Results.Json(at, PublicJson.Default.PublicLocation) : Results.NotFound();
        }).RequireRateLimiting(RateLimitPolicy);
        p.MapGet("", (string slug, IReadSession db, CancellationToken ct) =>
            WithProjectAsync(db, slug, ct, async () => Results.Json(await PublicReader.ProjectAsync(db, slug, ct), PublicJson.Default.PublicProject)));
        p.MapGet("/views", (string slug, IReadSession db, CancellationToken ct) =>
            WithProjectAsync(db, slug, ct, async () => Results.Json(await PublicReader.ViewsAsync(db, slug, ct), PublicJson.Default.ListPublicView)));
        p.MapGet("/items", (string slug, IReadSession db, CancellationToken ct) =>
            WithProjectAsync(db, slug, ct, async () => Results.Json(await PublicReader.ItemsAsync(db, slug, ct), PublicJson.Default.ListPublicItem)));
        p.MapGet("/items/{number:int}", (string slug, int number, IReadSession db, CancellationToken ct) =>
            WithProjectAsync(db, slug, ct, async () => await PublicReader.ItemAsync(db, slug, number, ct) is { } item
                ? Results.Json(item, PublicJson.Default.PublicItemDetail) : Results.NotFound()));
        p.MapGet("/insights", (string slug, IReadSession db, IClock clock, CancellationToken ct) =>
            WithProjectAsync(db, slug, ct, async () => Results.Json(
                await PublicReader.InsightsAsync(db, slug, DateOnly.FromDateTime(clock.UtcNow.UtcDateTime), ct), PublicJson.Default.PublicInsights)));
        p.MapGet("/reports", (string slug, IReadSession db, CancellationToken ct) =>
            WithProjectAsync(db, slug, ct, async () => Results.Json(await PublicReader.ReportsAsync(db, slug, ct), PublicJson.Default.ListPublicReport)));
        p.MapGet("/reports/{snapshotId:guid}/pdf", (string slug, Guid snapshotId, IReadSession db, ReportSandbox sandbox, CancellationToken ct) =>
            WithProjectAsync(db, slug, ct, () => PdfAsync(db, sandbox, slug, snapshotId, ct)));
    }

    private static async Task<IResult> WithProjectAsync(IReadSession db, string slug, CancellationToken ct, Func<Task<IResult>> body) =>
        await PublicReader.ProjectAsync(db, slug, ct) is null ? Results.NotFound() : await body();

    private static async Task<IResult> PdfAsync(IReadSession db, ReportSandbox sandbox, string slug, Guid snapshotId, CancellationToken ct)
    {
        if (await PublicReader.ReportAsync(db, slug, snapshotId, ct) is not { } report) return Results.NotFound();
        try
        {
            var pdf = await sandbox.RenderPdfAsync(PublicReportHtml.Title(report), PublicReportHtml.Render(report), PublicReportHtml.Css, ct);
            return Results.File(pdf.Content, "application/pdf", $"{report.LayoutKey}-{report.PeriodEnd:yyyy-MM-dd}.pdf");
        }
        catch (UnavailableException) { return Results.StatusCode(503); }
    }
}
