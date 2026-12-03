using System.Text.Json;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Reports.Persistence;
using Copilot.Modules.Tasks.Reports.Portfolio;
using Copilot.Modules.Tasks.Reports.Snapshots;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed class LayoutData(IReadSession db, ICurrentUser user)
{
    public async Task<LayoutDataSet> BuildAsync(LayoutOwner owner, LayoutPeriod period, CancellationToken ct)
    {
        if (owner.Project is not { } p) return await PortfolioAsync(owner.UserId, period, ct);
        var fields = (await db.LayoutFieldsAsync(p.WorkspaceId, p.Id, ct)).Select(f => f.Name.ToLowerInvariant()).ToHashSet();
        List<LayoutItem> items = [.. (await db.LayoutItemsAsync(p.WorkspaceId, p.Id, ct)).Select(Item)];
        var previous = await db.SnapshotPreviousAsync(p.Id, null, period.Start, ct);
        return new LayoutDataSet(p, period, items, fields, LayoutSnapshotData.Compare(previous?.Data, items));
    }

    private async Task<LayoutDataSet> PortfolioAsync(Guid userId, LayoutPeriod period, CancellationToken ct)
    {
        if (user.KeyWorkspaceId is not null) return new LayoutDataSet(null, period, [], new HashSet<string>(), [], []);
        var projects = await db.LayoutPortfolioProjectsAsync(userId, ct);
        var fields = (await db.LayoutPortfolioFieldsAsync(userId, ct)).Select(f => f.Name.ToLowerInvariant()).ToHashSet();
        var keys = projects.ToDictionary(x => x.Id, x => x.Key);
        List<LayoutItem> items = [.. (await db.LayoutPortfolioItemsAsync(userId, ct)).Select(r => LayoutPortfolio.Item(r, keys))];
        var previous = await db.SnapshotPreviousAsync(null, userId, period.Start, ct);
        return new LayoutDataSet(null, period, items, fields, LayoutSnapshotData.Compare(previous?.Data, items), LayoutPortfolio.Overview(projects, items));
    }

    private static LayoutItem Item(LayoutItemRow r) =>
        new(r.Id, r.Key, r.Title, r.Status, r.StatusCategory == "done", r.CreatedAt, r.UpdatedAt,
            JsonSerializer.Deserialize(r.Fields, LayoutJson.Default.DictionaryStringString) ?? []);
}
