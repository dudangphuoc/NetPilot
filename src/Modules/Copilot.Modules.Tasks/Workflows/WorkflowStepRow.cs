namespace Copilot.Modules.Tasks.Workflows;

public sealed record WorkflowStepRow(Guid FieldId, string Kind, Guid OptionId, string? OptionName, string? OptionCategory, bool SprintExists);
