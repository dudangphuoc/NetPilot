namespace Copilot.Modules.Knowledge.Context.Run;

public static class ContextBudget
{
    public static string More(int count) => $"(+{count} more; use context_search)";

    public static bool Fits(IReadOnlyList<ContextLine> lines, int total, int budget) =>
        lines.Count == total && lines.Sum(l => ContextTokens.Estimate(l.Text)) <= budget;

    public static ContextPick All(IReadOnlyList<ContextLine> lines) => new([.. lines.Select(l => l.Text)], [.. lines.Select(l => l.Id)]);

    public static ContextPick Pick(IReadOnlyList<ContextLine> lines, int total, int budget, IReadOnlyDictionary<Guid, double>? distances)
    {
        var room = budget - ContextTokens.Estimate(More(total));
        if (room < 0) return ContextPick.None;
        var chosen = new HashSet<Guid>();
        foreach (var line in Ranked(lines, distances))
        {
            var cost = ContextTokens.Estimate(line.Text);
            if (cost > room) continue;
            room -= cost;
            chosen.Add(line.Id);
        }
        var picked = lines.Where(l => chosen.Contains(l.Id)).ToList();
        return new([.. picked.Select(l => l.Text), More(total - picked.Count)], [.. picked.Select(l => l.Id)]);
    }

    private static IEnumerable<ContextLine> Ranked(IReadOnlyList<ContextLine> lines, IReadOnlyDictionary<Guid, double>? distances) =>
        lines.OrderBy(l => Distance(distances, l.Id)).ThenBy(l => l.Path, StringComparer.Ordinal).ThenBy(l => l.Uri, StringComparer.Ordinal);

    private static double Distance(IReadOnlyDictionary<Guid, double>? distances, Guid id) =>
        distances is not null && distances.TryGetValue(id, out var d) && !double.IsNaN(d) ? d : double.PositiveInfinity;
}
