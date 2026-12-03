using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Workflows;

public sealed record WorkflowStep(TaskItemFields? Fields, FieldValueRow? Value);
