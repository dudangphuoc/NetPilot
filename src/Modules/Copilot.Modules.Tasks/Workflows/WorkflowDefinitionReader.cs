using Copilot.Data;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Workflows;

public static class WorkflowDefinitionReader
{
    public static async Task<WorkflowDefinition> ReadAsync(IReadSession db, ProjectDetailRow project, CancellationToken ct)
    {
        var fields = await ProjectFieldsReader.ListAsync(db, project, ct);
        var status = fields.FirstOrDefault(f => f.Field.Kind == FieldKinds.Status);
        if (status is null) return new(null, [], [], [], []);
        var index = status.Options.Select((o, i) => (o.Id, i)).ToDictionary(x => x.Id, x => x.i);
        var counts = (await db.WorkflowStatusCountsAsync(project.WorkspaceId, project.Id, ct)).ToDictionary(c => c.Status, c => c.Count);
        var transitions = await db.WorkflowTransitionListAsync(project.WorkspaceId, project.Id, ct);
        var rules = await db.WorkflowListAsync(project.WorkspaceId, project.Id, ct);
        return new(status.Field.Id, status.Options,
            [.. status.Options.Select(o => counts.GetValueOrDefault(o.Name.ToLowerInvariant()))],
            [.. transitions.Where(t => index.ContainsKey(t.FromOptionId) && index.ContainsKey(t.ToOptionId))
                .Select(t => new WorkflowLink(index[t.FromOptionId], index[t.ToOptionId]))],
            [.. rules.Where(r => r.Enabled && r.FieldId == status.Field.Id && index.ContainsKey(r.OptionId))
                .Select(r => new WorkflowRule(r.Trigger, index[r.OptionId]))]);
    }
}
