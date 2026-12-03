using Copilot.Cqrs;
using Copilot.Modules.Files.Commands;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tasks.Reports.Projects;
using Copilot.Modules.Tasks.Reports.Templates;

namespace Copilot.Scenarios;

public static class TasksP11W10Scenarios
{
    private const string DocxType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p11w10_sprint_roadmap_insights_pdf", () => Pdf(f));
        yield return new("tasks_p11w10_bad_kind_and_outsider", () => Guards(f));
    }

    private static async Task<string?> Pdf(RunsFixture f)
    {
        var (p, template) = await SeedAsync(f);
        try
        {
            var failures = new List<string>();
            foreach (var kind in new[] { "sprint", "roadmap", "insights" })
            {
                var result = await f.As(f.Frank, m => m.Send(new ExportTaskProjectReportCommand(p.Id, kind, null, null, template, [])).AsTask());
                var file = await f.As(f.Frank, m => m.Query(new GetFileQuery(result.FileId)).AsTask());
                if (file.Content.Length == 0 || !file.Content.AsSpan().StartsWith("%PDF"u8) || result.FileName != $"{p.Key.ToLowerInvariant()}-{kind}.pdf")
                    failures.Add($"{kind}: {result.FileName} {file.Content.Length}");
            }
            return failures.Count == 0 ? null : string.Join("; ", failures);
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> Guards(RunsFixture f)
    {
        var (p, template) = await SeedAsync(f);
        try
        {
            var badKind = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new ExportTaskProjectReportCommand(p.Id, "weekly", null, null,
                template, [])).AsTask()));
            var outsider = await Throws<NotFoundException>(() => f.As(f.Erin, m => m.Send(new ExportTaskProjectReportCommand(p.Id, "sprint", null, null,
                template, [])).AsTask()));
            return Expect(badKind is not null, "bad kind accepted") ?? Expect(outsider is not null, "outsider exported a report");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<(ProjectDetailRow Project, Guid Template)> SeedAsync(RunsFixture f)
    {
        var key = "R" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant();
        var p = await f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand(key, "Dự án báo cáo", "", "team_planning")).AsTask());
        foreach (var title in new[] { "Một", "Hai" })
            await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(p.WorkspaceId, title, "", p.Id, null, null, null, null, null, null, null, [])).AsTask());
        var bytes = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", "task-template.docx"));
        var file = await f.As(f.Frank, m => m.Send(new UploadFileCommand(p.WorkspaceId, "task-template.docx", DocxType, bytes)).AsTask());
        var template = await f.As(f.Frank, m => m.Send(new UploadTaskTemplateCommand(p.WorkspaceId, null, file.Id)).AsTask());
        return (p, template.Id);
    }

    private static async Task DeleteAsync(RunsFixture f, ProjectDetailRow p) =>
        await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
