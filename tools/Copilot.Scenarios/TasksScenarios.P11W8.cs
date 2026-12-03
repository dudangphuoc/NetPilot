using Copilot.Cqrs;
using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Insights;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;

namespace Copilot.Scenarios;

public static class TasksP11W8Scenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p11w8_burnup_last_day", () => Burnup(f));
        yield return new("tasks_p11w8_breakdown_and_iterations", () => Breakdown(f));
        yield return new("tasks_p11w8_csv_bom_and_outsider", () => Csv(f));
    }

    private static async Task<string?> Burnup(RunsFixture f)
    {
        var p = await SeedAsync(f, "blank_table");
        try
        {
            var points = await f.As(f.Frank, m => m.Query(new GetProjectBurnupQuery(p.Id, null, null)).AsTask());
            var svg = BurnupSvg.Render(points);
            return Expect(points is [.., { Scope: 3, Done: 1 }], $"last {points.LastOrDefault()}")
                ?? Expect(svg.StartsWith("<svg", StringComparison.Ordinal) && svg.Contains("polyline", StringComparison.Ordinal), "svg");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> Breakdown(RunsFixture f)
    {
        var p = await SeedAsync(f, "team_planning");
        try
        {
            var byStatus = await f.As(f.Frank, m => m.Query(new GetProjectBreakdownQuery(p.Id, "status")).AsTask());
            var byPerson = await f.As(f.Frank, m => m.Query(new GetProjectBreakdownQuery(p.Id, "assignee")).AsTask());
            var iterations = await f.As(f.Frank, m => m.Query(new GetIterationProgressQuery(p.Id, null)).AsTask());
            var bad = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Query(new GetProjectBreakdownQuery(p.Id, "nope")).AsTask()));
            return Expect(byStatus.Sum(r => r.Total) == 3 && byStatus.Single(r => r.Label == "Done").Done == 1, $"status {byStatus.Count}")
                ?? Expect(byPerson is [{ Key: "", Total: 3 }], $"assignee {byPerson.Count}")
                ?? Expect(iterations.Count == 3 && iterations.All(i => i.Total == 0), $"iterations {iterations.Count}")
                ?? Expect(bad is not null, "bad group_by accepted");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> Csv(RunsFixture f)
    {
        var p = await SeedAsync(f, "blank_table");
        try
        {
            var file = await f.As(f.Frank, m => m.Send(new ExportProjectInsightsCsvCommand(p.Id, "burnup", null, null, null, null)).AsTask());
            var text = System.Text.Encoding.UTF8.GetString(file.Content, 3, file.Content.Length - 3);
            var outsider = await Throws<NotFoundException>(() => f.As(f.Erin, m => m.Query(new GetProjectBurnupQuery(p.Id, null, null)).AsTask()));
            var badKind = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new ExportProjectInsightsCsvCommand(p.Id, "x", null, null, null, null)).AsTask()));
            return Expect(file.Content is [0xEF, 0xBB, 0xBF, ..], "no BOM")
                ?? Expect(text.StartsWith("date,scope,done\r\n", StringComparison.Ordinal) && text.TrimEnd().EndsWith(",3,1", StringComparison.Ordinal), $"csv {text}")
                ?? Expect(file.FileId != Guid.Empty && file.Name.EndsWith("-burnup.csv", StringComparison.Ordinal), $"file {file.Name}")
                ?? Expect(outsider is not null, "outsider saw burnup")
                ?? Expect(badKind is not null, "bad kind accepted");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<ProjectDetailRow> SeedAsync(RunsFixture f, string template)
    {
        var key = "I" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant();
        var p = await f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand(key, "Dự án insights", "", template)).AsTask());
        var fields = await f.As(f.Frank, m => m.Query(new ListProjectFieldsQuery(p.Id)).AsTask());
        var status = fields.Single(v => v.Field.Kind == FieldKinds.Status);
        var done = status.Options.Single(o => o.Name == "Done").Id;
        var items = new List<ItemRow>();
        foreach (var title in new[] { "Một", "Hai", "Ba" }) items.Add(await f.As(f.Frank, m => m.Send(Item(p, title)).AsTask()));
        await f.As(f.Frank, m => m.Send(new SetItemFieldValueCommand(p.Id, items[0].Id, status.Field.Id, new(null, null, null, done))).AsTask());
        return p;
    }

    private static async Task DeleteAsync(RunsFixture f, ProjectDetailRow p) =>
        await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());

    private static CreateTaskItemCommand Item(ProjectDetailRow p, string title) =>
        new(p.WorkspaceId, title, "", p.Id, null, null, null, null, null, null, null, []);

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
