using System.Text.Json;
using Copilot.Data;
using Copilot.Modules.Tasks.Reports.Persistence;
using Copilot.Modules.Tasks.Reports.Snapshots;

namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed class LayoutData(IReadSession db)
{
    public async Task<LayoutDataSet> BuildAsync(LayoutOwner owner, LayoutPeriod period, CancellationToken ct)
    {
        if (owner.Project is not { } p) return new LayoutDataSet(null, period, [], new HashSet<string>(), []);
        var fields = (await db.LayoutFieldsAsync(p.WorkspaceId, p.Id, ct)).Select(f => f.Name.ToLowerInvariant()).ToHashSet();
        List<LayoutItem> items = [.. (await db.LayoutItemsAsync(p.WorkspaceId, p.Id, ct)).Select(Item)];
        var previous = await db.SnapshotPreviousAsync(p.Id, null, period.Start, ct);
        return new LayoutDataSet(p, period, items, fields, LayoutSnapshotData.Compare(previous?.Data, items));
    }

    private static LayoutItem Item(LayoutItemRow r) =>
        new(r.Id, r.Key, r.Title, r.Status, r.StatusCategory == "done", r.CreatedAt, r.UpdatedAt,
            JsonSerializer.Deserialize(r.Fields, LayoutJson.Default.DictionaryStringString) ?? []);
}
