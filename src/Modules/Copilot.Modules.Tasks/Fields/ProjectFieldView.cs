using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Fields;

public sealed record ProjectFieldView(FieldRow Field, List<FieldOptionRow> Options);
