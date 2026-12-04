using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Workflows;

public sealed record WorkflowDefinition(Guid? StatusFieldId, List<FieldOptionRow> Statuses, List<int> ItemCounts, List<WorkflowLink> Transitions,
    List<WorkflowRule> Rules);
