using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Fields;

public sealed record ItemFieldData(List<FieldValueRow> Values, List<FieldSubIssuesRow> SubIssues);
