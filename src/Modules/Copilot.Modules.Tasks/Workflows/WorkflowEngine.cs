using Copilot.Data;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Items;

namespace Copilot.Modules.Tasks.Workflows;

public sealed class WorkflowEngine(IWriteSession db)
{
    public async Task<WorkflowStep?> StepAsync(Guid workspaceId, Guid itemId, string trigger, CancellationToken ct)
    {
        var s = await db.WorkflowStepAsync(workspaceId, itemId, trigger, ct);
        return s switch
        {
            { Kind: FieldKinds.Status, OptionName: { } name } => new(new TaskItemFields { Status = name, StatusCategory = s.OptionCategory ?? "todo" }, null),
            { Kind: FieldKinds.Iteration, SprintExists: true } => new(new TaskItemFields { SprintId = new(s.OptionId) }, null),
            { Kind: FieldKinds.SingleSelect, OptionName: not null } => new(null, new(itemId, s.FieldId, null, null, null, s.OptionId)),
            _ => null,
        };
    }
}
