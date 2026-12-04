using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Workflows;

public static class WorkflowDefinitionRules
{
    public static List<FieldOptionInput> Statuses(List<FieldOptionInput> input, List<FieldOptionRow> current)
    {
        var statuses = SetFieldOptionsCommandHandler.Clean(input, true);
        if (statuses.Any(s => s.Id is { } id && current.All(o => o.Id != id))) throw FieldRules.Invalid("statuses", "A status id is not a status of this project");
        return statuses;
    }

    public static void Check(SaveProjectWorkflowDefinitionCommand c, int count)
    {
        bool InRange(int i) => i >= 0 && i < count;
        if (c.Transitions.Any(t => !InRange(t.From) || !InRange(t.To) || t.From == t.To))
            throw FieldRules.Invalid("transitions", "Each transition joins two different statuses of the workflow");
        if (c.Transitions.Distinct().Count() != c.Transitions.Count) throw FieldRules.Invalid("transitions", "Duplicate transition");
        if (c.Rules.Any(r => !WorkflowTriggers.All.Contains(r.Trigger) || !InRange(r.To)))
            throw FieldRules.Invalid("rules", $"Rules use one of {string.Join(", ", WorkflowTriggers.All)} and a status of the workflow");
        if (c.Rules.Select(r => r.Trigger).Distinct().Count() != c.Rules.Count) throw FieldRules.Invalid("rules", "One rule per trigger");
        if (c.Moves.Any(m => !InRange(m.To))) throw FieldRules.Invalid("moves", "Tasks move to a status of the workflow");
    }

    public static List<(string Old, string New, string Category)> Remap(WorkflowDefinition before, List<FieldOptionInput> statuses, Guid[] ids,
        List<WorkflowStatusMove> moves)
    {
        var map = new List<(string Old, string New, string Category)>();
        for (var i = 0; i < before.Statuses.Count; i++)
        {
            var old = before.Statuses[i];
            var target = Array.IndexOf(ids, old.Id) is var kept and >= 0 ? kept : moves.FirstOrDefault(m => m.RemovedId == old.Id)?.To ?? -1;
            if (target < 0 && before.ItemCounts[i] > 0)
                throw FieldRules.Invalid("moves", $"Status \"{old.Name}\" still has {before.ItemCounts[i]} tasks; choose a status to move them to");
            if (target < 0) continue;
            var next = statuses[target];
            if (next.Name != old.Name || next.Category != old.Category) map.Add((old.Name, next.Name, next.Category ?? "todo"));
        }
        return map;
    }
}
