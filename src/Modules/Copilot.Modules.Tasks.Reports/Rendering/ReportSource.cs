using System.Text.Json.Nodes;
using Copilot.Modules.Tasks.Reports.Persistence;

namespace Copilot.Modules.Tasks.Reports.Rendering;

public sealed record ReportSource(TemplateRow Template, IReadOnlyList<SectionRow> Sections, JsonObject Data);
