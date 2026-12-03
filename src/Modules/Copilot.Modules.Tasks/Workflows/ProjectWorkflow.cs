namespace Copilot.Modules.Tasks.Workflows;

public sealed record ProjectWorkflow(Guid Id, Guid ProjectId, string Trigger, Guid FieldId, Guid OptionId, bool Enabled, DateTimeOffset UpdatedAt);
