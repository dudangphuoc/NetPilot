using Copilot.Modules.Tasks.Fields;

namespace Copilot.Modules.Tasks.Views;

public static class ViewGroups
{
    public static List<ProjectItemGroup> Build(List<ViewItemRow> rows, ViewPlan plan, List<ProjectFieldView> fields)
    {
        if (plan.GroupKind == ViewPlan.None) return [new("", "", "", [.. rows.Select(Item)])];
        var byKey = rows.ToLookup(r => r.GroupKey ?? "");
        List<ProjectItemGroup> groups = byKey.Contains("") ? [new("", "", "", [.. byKey[""].Select(Item)])] : [];
        if (plan.GroupKind is "status" or "option")
        {
            var options = fields.First(f => f.Field.Id == plan.GroupFieldId).Options;
            groups.AddRange(options.Select(o => new ProjectItemGroup(o.Id.ToString(), o.Name, o.Color, [.. byKey[o.Id.ToString()].Select(Item)])));
            return groups;
        }
        groups.AddRange(byKey.Where(g => g.Key.Length > 0).OrderBy(g => g.First().GroupName ?? "", StringComparer.Ordinal)
            .Select(g => new ProjectItemGroup(g.Key, g.First().GroupName ?? "", "", [.. g.Select(Item)])));
        return groups;
    }

    private static ProjectViewItem Item(ViewItemRow r) => new(r.ToItem(), r.StartOn, r.TargetOn);
}
