using Copilot.Cqrs;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Journal;
using Copilot.Modules.Tasks.Policies;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksJournalScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_journal_comments_and_worklogs_roundtrip", () => RoundTrip(f));
        yield return new("tasks_journal_write_needs_permission_and_workspace", () => Guards(f));
    }

    private static async Task<string?> RoundTrip(RunsFixture f)
    {
        var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(f.Workspace, "Nhật ký task", "", null, null, null, null, null, null, null, null, [])).AsTask());
        var day = new DateTimeOffset(2026, 11, 30, 5, 0, 0, TimeSpan.Zero);
        await f.As(f.Frank, m => m.Send(new AddTaskCommentCommand(f.Workspace, item.Id, "  **Đã xong** phần đầu  ")).AsTask());
        await f.As(f.Frank, m => m.Send(new AddTaskWorklogCommand(f.Workspace, item.Id, 5400, day, " Viết tài liệu ")).AsTask());
        await f.As(f.Frank, m => m.Send(new AddTaskWorklogCommand(f.Workspace, item.Id, 1800, day.AddDays(1), "")).AsTask());
        var empty = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new AddTaskCommentCommand(f.Workspace, item.Id, "   ")).AsTask()));
        var tooShort = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new AddTaskWorklogCommand(f.Workspace, item.Id, 30, day, "")).AsTask()));
        var longNote = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new AddTaskWorklogCommand(f.Workspace, item.Id, 600, day,
            new string('x', TaskJournal.MaxNote + 1))).AsTask()));
        var comments = await f.As(f.Frank, m => m.Query(new ListTaskCommentsQuery(f.Workspace, item.Id, 0)).AsTask());
        var logs = await f.As(f.Frank, m => m.Query(new ListTaskWorklogsQuery(f.Workspace, item.Id, 0)).AsTask());
        return Expect(comments is [{ Body: "**Đã xong** phần đầu", Source: "copilot", AuthorName: "Frank", ExternalId: null }],
                $"comments: {string.Join(" | ", comments.Select(c => $"{c.Source}:{c.Body}:{c.AuthorName}"))}")
            ?? Expect(logs is [{ Seconds: 5400, Note: "Viết tài liệu", PersonName: "Frank" }, { Seconds: 1800, Note: "" }] && logs[0].StartedAt == day
                && logs.Sum(l => l.Seconds) == 7200, $"worklogs: {string.Join(" | ", logs.Select(l => $"{l.Seconds}:{l.StartedAt:O}:{l.Note}:{l.PersonName}"))}")
            ?? Expect(empty is not null && tooShort is not null && longNote is not null, $"validation: empty={empty is not null} short={tooShort is not null} note={longNote is not null}");
    }

    private static async Task<string?> Guards(RunsFixture f)
    {
        var (reader, outsider, other) = await SeedAsync(f);
        var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(f.Workspace, "Nhật ký riêng", "", null, null, null, null, null, null, null, null, [])).AsTask());
        await f.As(f.Frank, m => m.Send(new AddTaskCommentCommand(f.Workspace, item.Id, "Bình luận nội bộ")).AsTask());
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(other, TaskFeatures.Core, true, "")).AsTask());
        var readerSees = await f.As(reader, m => m.Query(new ListTaskCommentsQuery(f.Workspace, item.Id, 0)).AsTask());
        var readerComment = await Throws<ForbiddenException>(() => f.As(reader, m => m.Send(new AddTaskCommentCommand(f.Workspace, item.Id, "x")).AsTask()));
        var readerLog = await Throws<ForbiddenException>(() => f.As(reader, m => m.Send(new AddTaskWorklogCommand(f.Workspace, item.Id, 600, DateTimeOffset.UnixEpoch, "")).AsTask()));
        var outsiderList = await Throws<ForbiddenException>(() => f.As(outsider, m => m.Query(new ListTaskWorklogsQuery(f.Workspace, item.Id, 0)).AsTask()));
        var crossList = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Query(new ListTaskCommentsQuery(other, item.Id, 0)).AsTask()));
        var crossLogs = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Query(new ListTaskWorklogsQuery(other, item.Id, 0)).AsTask()));
        var crossAdd = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Send(new AddTaskCommentCommand(other, item.Id, "lạc chỗ")).AsTask()));
        var after = await f.As(f.Gina, m => m.Query(new ListTaskCommentsQuery(f.Workspace, item.Id, 0)).AsTask());
        return Expect(readerSees is [{ Body: "Bình luận nội bộ" }], $"reader sees {readerSees.Count} comments")
            ?? Expect(readerComment?.Reason == "IAM_PERMISSION_DENIED" && readerLog?.Reason == "IAM_PERMISSION_DENIED",
                $"reader writes: {readerComment?.Reason ?? "allowed"}, {readerLog?.Reason ?? "allowed"}")
            ?? Expect(outsiderList?.Reason == "IAM_PERMISSION_DENIED", $"outsider list: {outsiderList?.Reason ?? "allowed"}")
            ?? Expect(crossList?.Reason == "TASKS_ITEM_NOT_FOUND" && crossLogs?.Reason == "TASKS_ITEM_NOT_FOUND" && crossAdd?.Reason == "TASKS_ITEM_NOT_FOUND",
                $"other workspace: {crossList?.Reason ?? "visible"}, {crossLogs?.Reason ?? "visible"}, {crossAdd?.Reason ?? "written"}")
            ?? Expect(after.Count == 1, $"comments after cross-workspace write: {after.Count}");
    }

    private static async Task<(Guid Reader, Guid Outsider, Guid Other)> SeedAsync(RunsFixture f)
    {
        var (reader, outsider, other) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(SeedSql, conn);
        foreach (var (name, value) in new[] { ("reader", reader), ("outsider", outsider), ("other", other), ("ws", f.Workspace), ("gina", f.Gina) })
            cmd.Parameters.AddWithValue(name, value);
        cmd.Parameters.AddWithValue("tag", other.ToString("N")[^8..]);
        await cmd.ExecuteNonQueryAsync();
        f.Get<RoleMatrix>().Invalidate();
        return (reader, outsider, other);
    }

    private const string SeedSql = """
        INSERT INTO iam.roles (name, label) VALUES ('tasks-reader', 'Tasks reader') ON CONFLICT DO NOTHING;
        INSERT INTO iam.role_permissions (role, permission) VALUES ('tasks-reader', 'tasks.read') ON CONFLICT DO NOTHING;
        INSERT INTO iam.users (id, email, name, is_instance_admin, created_at) VALUES
          (@reader, 'rita-' || @tag || '@copilot.local', 'Rita', false, now()), (@outsider, 'oscar-' || @tag || '@copilot.local', 'Oscar', false, now());
        INSERT INTO iam.workspaces (id, slug, name, created_at) VALUES (@other, 'journal-' || @tag, 'Journal other', now());
        INSERT INTO iam.members (workspace_id, user_id, role, created_at) VALUES (@ws, @reader, 'tasks-reader', now()), (@other, @gina, 'admin', now());
        """;

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
