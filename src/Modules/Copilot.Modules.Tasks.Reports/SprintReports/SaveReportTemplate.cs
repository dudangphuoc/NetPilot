using System.Text.Json;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Reports.SprintReports;

[Access(AccessKind.Authenticated)]
public sealed record SaveReportTemplateCommand(Guid? Id, string Kind, string Name, string Config) : ICommand<ReportTemplateRow>;

public sealed class SaveReportTemplateCommandHandler(IWriteSession db, ICurrentUser user, IClock clock) : ICommandHandler<SaveReportTemplateCommand, ReportTemplateRow>
{
    private static readonly string[] Kinds = ["sprint", "weekly", "release_notes"];

    public async ValueTask<ReportTemplateRow> Handle(SaveReportTemplateCommand c, CancellationToken ct)
    {
        var owner = user.RequireUser();
        var name = (c.Name ?? "").Trim();
        var errors = new Dictionary<string, string>();
        if (!Kinds.Contains(c.Kind)) errors["kind"] = "One of sprint, weekly, release_notes";
        if (name.Length is < 1 or > 120) errors["name"] = "1–120 characters";
        if (!IsObject(c.Config)) errors["config"] = "A JSON object of at most 20000 characters";
        if (errors.Count > 0) throw new ValidationException(errors);
        var id = c.Id ?? Ids.New();
        if (c.Id is not null && await db.ReportTemplateGetAsync(id, owner, ct) is null) throw NotFound();
        await db.ReportTemplateUpsertAsync(id, owner, c.Kind, name, c.Config, clock.UtcNow, ct);
        return await db.ReportTemplateGetAsync(id, owner, ct) ?? throw NotFound();
    }

    private static bool IsObject(string config)
    {
        if (string.IsNullOrWhiteSpace(config) || config.Length > 20000) return false;
        try
        {
            using var doc = JsonDocument.Parse(config);
            return doc.RootElement.ValueKind == JsonValueKind.Object;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static NotFoundException NotFound() => new("TASKS_REPORT_TEMPLATE_NOT_FOUND", "No such report template");
}
