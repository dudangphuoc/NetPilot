using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;

namespace Copilot.Modules.Tasks.Quality.Snapshots;

[RequiresPermission("tasks.read")]
public sealed record ExportTaskQualityPdfCommand(Guid WorkspaceId, Guid? PersonId, DateOnly? FromMonth, DateOnly? ToMonth,
    IReadOnlyDictionary<string, string> Labels) : ICommand<TaskExportResult>;

public sealed class ExportTaskQualityPdfCommandHandler(IReadSession db, QualityReader reader, TaskPolicies policies, ITaskDocumentExporter exporter)
    : ICommandHandler<ExportTaskQualityPdfCommand, TaskExportResult>
{
    public const int MaxLabel = 200;

    public async ValueTask<TaskExportResult> Handle(ExportTaskQualityPdfCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.Quality, ct);
        var bad = c.Labels.Where(l => l.Value.Length > MaxLabel || !QualityReportHtml.DefaultLabels.ContainsKey(l.Key)).Select(l => l.Key).ToList();
        if (bad.Count > 0) throw new ValidationException(bad.ToDictionary(k => $"labels.{k}", _ => $"Known label key, at most {MaxLabel} characters"));
        var list = await reader.ReadAsync(c.WorkspaceId, c.PersonId, c.FromMonth, c.ToMonth, ct);
        var (from, to) = reader.Months(c.FromMonth, c.ToMonth);
        var names = (await db.ListPeopleAsync(c.WorkspaceId, ct)).ToDictionary(p => p.Id, p => p.DisplayName);
        string Label(string key) => c.Labels.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v.Trim()
            : QualityReportHtml.DefaultLabels.GetValueOrDefault(key, key);
        var html = QualityReportHtml.Render(list.Snapshots, names, Label, from, to, list.Truncated);
        return await exporter.ExportPdfAsync(new TaskDocument(c.WorkspaceId, Label("title"), html, QualityReportHtml.Css), ct);
    }
}
