using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;

namespace Copilot.Modules.Tasks.Workflows;

public sealed class WorkflowTrigger(ItemWriter writer) : ITaskWorkflowTrigger
{
    public Task FireAsync(Guid workspaceId, Guid itemId, string trigger, CancellationToken ct) =>
        writer.FireWorkflowAsync(workspaceId, itemId, trigger, ct);
}
