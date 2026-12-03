using System.Text.Json;
using Copilot.Data;

namespace Copilot.Modules.Tasks.Public;

public static class PublicReader
{
    public const int BurnupDays = 30;

    public static bool IsSlug(string? slug) => slug is { Length: 16 } && slug.All(c => c is >= 'A' and <= 'Z' or >= '2' and <= '7');

    public static Task<PublicProject?> ProjectAsync(IReadSession db, string slug, CancellationToken ct) =>
        IsSlug(slug) ? db.PublicProjectAsync(slug, ct) : Task.FromResult<PublicProject?>(null);

    public static Task<List<PublicView>> ViewsAsync(IReadSession db, string slug, CancellationToken ct) => db.PublicViewsAsync(slug, ct);

    public static async Task<List<PublicItem>> ItemsAsync(IReadSession db, string slug, CancellationToken ct) =>
        [.. (await db.PublicItemsAsync(slug, null, ct)).Select(r => Item(r, slug))];

    public static async Task<PublicItemDetail?> ItemAsync(IReadSession db, string slug, int number, CancellationToken ct)
    {
        if ((await db.PublicItemsAsync(slug, number, ct)) is not [var row]) return null;
        return new PublicItemDetail(Item(row, slug), [.. (await db.PublicCommentsAsync(slug, number, ct)).Select(c => c with { Body = PublicFiles.Rewrite(c.Body, slug) })]);
    }

    public static async Task<PublicInsights> InsightsAsync(IReadSession db, string slug, DateOnly today, CancellationToken ct) =>
        new(await db.PublicBurnupAsync(slug, today.AddDays(1 - BurnupDays), today, ct), await db.PublicBreakdownAsync(slug, ct));

    public static Task<List<PublicReport>> ReportsAsync(IReadSession db, string slug, CancellationToken ct) => db.PublicReportsAsync(slug, ct);

    public static Task<PublicReportRow?> ReportAsync(IReadSession db, string slug, Guid id, CancellationToken ct) => db.PublicReportAsync(slug, id, ct);

    private static PublicItem Item(PublicItemRow r, string slug) =>
        new(r.Number, r.Title, PublicFiles.Rewrite(r.Body, slug), r.Status, r.Closed, r.CreatedAt, r.UpdatedAt, r.ClosedAt, r.Assignee, Fields(r.Fields));

    private static Dictionary<string, string> Fields(string json)
    {
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        using var doc = JsonDocument.Parse(json);
        foreach (var p in doc.RootElement.EnumerateObject())
            if (p.Value.ValueKind == JsonValueKind.String) fields[p.Name] = p.Value.GetString() ?? "";
        return fields;
    }
}
