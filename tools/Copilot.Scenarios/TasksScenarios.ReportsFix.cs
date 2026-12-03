using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Files.Commands;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Policies;
using Copilot.Modules.Tasks.Reports.Exports;
using Copilot.Modules.Tasks.Reports.Rendering;
using Copilot.Modules.Tasks.Reports.Templates;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksReportsFixScenarios
{
    private const string DocxType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_fix_reports_batch_items_escape_and_policy", () => Batch(f));
        yield return new("tasks_fix_reports_failed_record_deletes_pdf", () => Cleanup(f));
        yield return new("tasks_fix_reports_failed_commit_deletes_pdf", () => CommitFailure(f));
    }

    private static async Task<string?> Batch(RunsFixture f)
    {
        var template = await TemplateAsync(f, "Mẫu *đậm* [x](y)");
        var a = await ItemAsync(f, "Báo cáo A");
        var b = await ItemAsync(f, "Báo cáo B");
        var result = await f.As(f.Frank, m => m.Send(new ExportTaskPdfCommand(f.Workspace, template, [b, a, b])).AsTask());
        var missing = await Throws<NotFoundException>(() => f.As(f.Frank, m => m.Send(new ExportTaskPdfCommand(f.Workspace, template, [a, Guid.CreateVersion7()])).AsTask()));
        var sink = new ScenarioTimelineSink(false);
        await ExportWithAsync(f, sink, template, [a]);
        var data = ReportData.Build("t", [new ItemRow(a, f.Workspace, null, "T-1", "x", "", "s", "<b>done</b>", null, null, null, null, null, null, [], null,
            DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, 1)], new Dictionary<Guid, string>(), DateTimeOffset.UnixEpoch);
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.Reports, false, "")).AsTask());
        var off = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new ExportTaskPdfCommand(f.Workspace, template, [a])).AsTask()));
        var body = sink.Bodies.SingleOrDefault() ?? "";
        return Expect(result.ContentType == "application/pdf", $"batch export: {result.FileName}")
            ?? Expect(missing?.Reason == "TASKS_ITEM_NOT_FOUND", $"missing item: {missing?.Reason ?? "exported"}")
            ?? Expect(body.Contains(@"Mẫu \*đậm\* \[x\]\(y\)", StringComparison.Ordinal), $"timeline body: {body}")
            ?? Expect(data["task"]?["status_category"]?.GetValue<string>() == "&lt;b&gt;done&lt;/b&gt;", $"status_category: {data["task"]?["status_category"]}")
            ?? Expect(off?.Reason == "TASKS_FEATURE_DISABLED", $"reports off: {off?.Reason ?? "exported"}");
    }

    private static async Task<string?> Cleanup(RunsFixture f)
    {
        var template = await TemplateAsync(f, "Mẫu dọn file");
        var item = await ItemAsync(f, "Báo cáo lỗi");
        var before = await LiveFilesAsync(f);
        var failed = await Throws<InvalidOperationException>(() => ExportWithAsync(f, new ScenarioTimelineSink(true), template, [item]));
        var after = await LiveFilesAsync(f);
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.Reports, false, "")).AsTask());
        return Expect(failed?.Message == "scenario sink failure", $"export error: {failed?.Message ?? "none"}")
            ?? Expect(after == before, $"live generated files {before} -> {after}");
    }

    private static async Task<string?> CommitFailure(RunsFixture f)
    {
        var template = await TemplateAsync(f, "Mẫu commit lỗi");
        var item = await ItemAsync(f, "Báo cáo commit lỗi");
        var before = await LiveFilesAsync(f);
        await ExecAsync(f, "CREATE FUNCTION scenario_commit_trap() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'scenario commit failure'; END $$; "
            + "CREATE CONSTRAINT TRIGGER scenario_commit_trap AFTER INSERT ON tasks_reports.exports DEFERRABLE INITIALLY DEFERRED FOR EACH ROW "
            + $"WHEN (NEW.template_id = '{template}') EXECUTE FUNCTION scenario_commit_trap()");
        PostgresException? failed;
        try { failed = await Throws<PostgresException>(() => f.As(f.Frank, m => m.Send(new ExportTaskPdfCommand(f.Workspace, template, [item])).AsTask())); }
        finally { await ExecAsync(f, "DROP TRIGGER scenario_commit_trap ON tasks_reports.exports; DROP FUNCTION scenario_commit_trap()"); }
        var after = await LiveFilesAsync(f);
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.Reports, false, "")).AsTask());
        return Expect(failed?.MessageText == "scenario commit failure", $"commit error: {failed?.MessageText ?? "none"}")
            ?? Expect(after == before, $"live generated files after a failed commit {before} -> {after}");
    }

    private static async Task ExecAsync(RunsFixture f, string sql)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync();
    }

    private static Task<bool> ExportWithAsync(RunsFixture f, ScenarioTimelineSink sink, Guid template, Guid[] items) => f.InScope(f.Frank, async sp =>
    {
        var db = sp.GetRequiredService<IWriteSession>();
        await db.BeginAsync(CancellationToken.None);
        var exporter = new PdfTaskExporter(db, sp.GetRequiredService<ICurrentUser>(), sp.GetRequiredService<TaskPolicies>(), sp.GetRequiredService<ReportComposer>(),
            sp.GetRequiredService<ReportSandbox>(), sp.GetRequiredService<FileStore>(), [sink], sp.GetRequiredService<IClock>(),
            sp.GetRequiredService<IAfterRollback>());
        try
        {
            await exporter.ExportAsync(new TaskExportRequest(f.Workspace, items, template, "pdf"), CancellationToken.None);
        }
        finally
        {
            await db.RollbackAsync(CancellationToken.None);
        }
        return true;
    });

    private static async Task<Guid> TemplateAsync(RunsFixture f, string name)
    {
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.Core, true, "")).AsTask());
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.Reports, true, "")).AsTask());
        var bytes = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", "task-template.docx"));
        var file = await f.As(f.Frank, m => m.Send(new UploadFileCommand(f.Workspace, "task-template.docx", DocxType, bytes)).AsTask());
        return (await f.As(f.Frank, m => m.Send(new UploadTaskTemplateCommand(f.Workspace, name, file.Id)).AsTask())).Id;
    }

    private static async Task<Guid> ItemAsync(RunsFixture f, string title) =>
        (await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(f.Workspace, title, "", null, null, null, null, null, null, null, null, [])).AsTask())).Id;

    private static async Task<long> LiveFilesAsync(RunsFixture f)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT count(*) FROM files.files WHERE workspace_id = @ws AND user_id = @u AND deleted_at IS NULL", conn);
        cmd.Parameters.AddWithValue("ws", f.Workspace);
        cmd.Parameters.AddWithValue("u", f.Frank);
        return (long)(await cmd.ExecuteScalarAsync() ?? 0L);
    }

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
