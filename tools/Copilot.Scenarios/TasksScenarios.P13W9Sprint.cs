using Copilot.Cqrs;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tasks.Reports.SprintReports;
using Copilot.Modules.Tasks.Sprints;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksP13W9SprintScenarios
{
    private static readonly DateOnly Start = new(2026, 11, 2);
    private static readonly DateOnly End = new(2026, 11, 15);

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p13w9_sprint_report_released_vs_not_with_reasons", () => Report(f));
        yield return new("tasks_p13w9_report_templates_owner_only", () => Templates(f));
    }

    private static async Task<string?> Report(RunsFixture f)
    {
        var p = await f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand(Key(), "Sprint report", "", "none")).AsTask());
        try
        {
            var sprint = await f.As(f.Frank, m => m.Send(new CreateTaskSprintCommand(p.WorkspaceId, p.Id, "Sprint 7", Start, End, null)).AsTask());
            var shipped = await ItemAsync(f, p, "Shipped", "Done", "done", [], sprint.Id);
            var waiting = await ItemAsync(f, p, "Done no release", "Done", "done", [], sprint.Id);
            var drafted = await ItemAsync(f, p, "Done in draft", "Done", "done", [], sprint.Id);
            var blocked = await ItemAsync(f, p, "Blocked", "In progress", "in_progress", ["blocked"], sprint.Id);
            var review = await ItemAsync(f, p, "Reviewing", "In review", "in_progress", [], sprint.Id);
            var late = await ItemAsync(f, p, "Late", "Todo", "todo", [], sprint.Id);
            await ReleaseAsync(f, p, "1.4.0", "published", shipped.Id, new DateTimeOffset(2026, 11, 13, 9, 0, 0, TimeSpan.Zero));
            await ReleaseAsync(f, p, "1.5.0", "draft", drafted.Id, null);
            await f.As(f.Frank, m => m.Send(new SetTaskReleaseNoteCommand(waiting.Id, "Waiting for the store review")).AsTask());
            await f.As(f.Frank, m => m.Send(new SetSprintGoalCommand(p.Id, sprint.Id, "Checkout v2")).AsTask());
            var report = await f.As(f.Frank, m => m.Query(new GetSprintReportQuery(p.Id, sprint.Id)).AsTask());
            var byKey = report.Lines.ToDictionary(l => l.Item.Id);
            var reasons = string.Join(", ", report.Lines.Select(l => $"{l.Item.Title}={(l.Released ? "released" : l.Reason)}"));
            var snapshot = await f.As(f.Frank, m => m.Send(new SnapshotSprintReportCommand(p.Id, sprint.Id)).AsTask());
            var outsider = await Throws(() => f.As(f.Erin, m => m.Query(new GetSprintReportQuery(p.Id, sprint.Id)).AsTask()));
            return Expect(report.Sprint is { Name: "Sprint 7", Goal: "Checkout v2" }, $"sprint: {report.Sprint}")
                ?? Expect(report.Lines.Count == 6, $"lines: {report.Lines.Count}")
                ?? Expect(byKey[shipped.Id] is { Released: true, Progress: 100, Item.ReleaseVersion: "1.4.0" }, reasons)
                ?? Expect(byKey[waiting.Id] is { Released: false, Reason: SprintReleaseReasons.NoRelease, Item.ReleaseNote: "Waiting for the store review" }, reasons)
                ?? Expect(byKey[drafted.Id].Reason == SprintReleaseReasons.ReleaseDraft, reasons)
                ?? Expect(byKey[blocked.Id].Reason == SprintReleaseReasons.Blocked, reasons)
                ?? Expect(byKey[review.Id].Reason == SprintReleaseReasons.InReview, reasons)
                ?? Expect(byKey[late.Id].Reason == SprintReleaseReasons.CarriedOver, reasons)
                ?? Expect(report.Risks.Any(r => r.Code == "blocked" && r.ItemKeys.Contains(blocked.Key)), "no blocked risk")
                ?? Expect(snapshot.LayoutKey == SnapshotSprintReportCommandHandler.LayoutKey && snapshot.PeriodStart == Start, $"snapshot: {snapshot.LayoutKey}")
                ?? Expect(outsider, "an outsider read the sprint report");
        }
        finally
        {
            await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
        }
    }

    private static async Task<string?> Templates(RunsFixture f)
    {
        var saved = await f.As(f.Frank, m => m.Send(new SaveReportTemplateCommand(null, "sprint", "My sprint", """{"sections":["summary"]}""")).AsTask());
        var renamed = await f.As(f.Frank, m => m.Send(new SaveReportTemplateCommand(saved.Id, "sprint", "Renamed", """{"sections":[]}""")).AsTask());
        var erinSees = await f.As(f.Erin, m => m.Query(new ListReportTemplatesQuery()).AsTask());
        var erinDelete = await Throws(() => f.As(f.Erin, m => m.Send(new DeleteReportTemplateCommand(saved.Id)).AsTask()));
        var badConfig = await Throws(() => f.As(f.Frank, m => m.Send(new SaveReportTemplateCommand(null, "sprint", "x", "[1]")).AsTask()));
        await f.As(f.Frank, m => m.Send(new DeleteReportTemplateCommand(saved.Id)).AsTask());
        var left = await f.As(f.Frank, m => m.Query(new ListReportTemplatesQuery()).AsTask());
        return Expect(renamed is { Name: "Renamed", Config: """{"sections": []}""" } && renamed.Id == saved.Id, $"renamed: {renamed.Name} {renamed.Config}")
            ?? Expect(erinSees.All(t => t.Id != saved.Id) && erinDelete, "another user reached the template")
            ?? Expect(badConfig, "a non-object config was accepted")
            ?? Expect(left.All(t => t.Id != saved.Id), "the template was not deleted");
    }

    private static Task<ItemRow> ItemAsync(RunsFixture f, ProjectDetailRow p, string title, string status, string category, string[] labels, Guid sprint) =>
        f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(p.WorkspaceId, title, "", p.Id, status, category, null, null, null, 3600, 3m, labels, sprint)).AsTask());

    private static async Task ReleaseAsync(RunsFixture f, ProjectDetailRow p, string version, string status, Guid item, DateTimeOffset? publishedAt)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO tasks_history.releases (id, workspace_id, project_id, version, revision, status, title, body, item_refs, range_to, created_at, updated_at, published_at)
            VALUES (gen_random_uuid(), @ws, @p, @v, CASE WHEN @s = 'published' THEN 1 ELSE 0 END, @s, @v, '', jsonb_build_array(jsonb_build_object('item_id', @i::text)),
                    now(), now(), now(), @at)
            """, conn);
        cmd.Parameters.AddWithValue("ws", p.WorkspaceId);
        cmd.Parameters.AddWithValue("p", p.Id);
        cmd.Parameters.AddWithValue("v", version);
        cmd.Parameters.AddWithValue("s", status);
        cmd.Parameters.AddWithValue("i", item);
        cmd.Parameters.AddWithValue("at", publishedAt is { } at ? at : DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<bool> Throws(Func<Task> body)
    {
        try
        {
            await body();
            return false;
        }
        catch (AppException)
        {
            return true;
        }
    }

    private static string Key() => "S" + new string([.. Guid.CreateVersion7().ToString("N")[^7..].Select(c => (char)('A' + c % 26))]);

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
