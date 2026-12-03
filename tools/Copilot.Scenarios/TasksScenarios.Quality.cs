using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.People;
using Copilot.Modules.Tasks.Policies;
using Copilot.Modules.Tasks.Quality.Snapshots;
using Copilot.Modules.Tasks.Quality.Sync;
using Copilot.Security;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksQualityScenarios
{
    private static readonly DateOnly June = new(2026, 6, 1);

    private static readonly (string Metric, decimal Value, int Sample)[] FrankJune =
    [
        ("changes_requested_rounds_avg", 1m, 2), ("cycle_time_median_hours", 36m, 3), ("done_count", 6m, 6), ("on_time_rate", 0.6m, 5), ("reopen_rate", 0.1667m, 6),
    ];

    private static readonly (string Metric, decimal Value, int Sample)[] QuinnJune =
        [("changes_requested_rounds_avg", 1m, 1), ("done_count", 1m, 1), ("reopen_rate", 0m, 1)];

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_quality_off_denied_compute_admin_only", () => Gate(f));
        yield return new("tasks_quality_metrics_match_hand_counts_member_sees_own", () => Metrics(f));
        yield return new("tasks_quality_pdf_through_reports_member_sees_own", () => Pdf(f));
        yield return new("tasks_quality_worker_refreshes_and_purges_after_24_months", () => Worker(f));
        foreach (var fix in TasksHistoryQualityFixScenarios.All(f)) yield return fix;
    }

    private static async Task<string?> Gate(RunsFixture f)
    {
        await SetAsync(f, TaskFeatures.Core, true);
        await SetAsync(f, TaskFeatures.Quality, false);
        var off = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Query(new ListTaskQualityQuery(f.Workspace, null, null, null)).AsTask()));
        var offCompute = await Throws<ForbiddenException>(() => f.As(f.Gina, m => m.Send(new ComputeTaskQualityCommand(f.Workspace, June)).AsTask()));
        await SetAsync(f, TaskFeatures.Quality, true);
        var memberCompute = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new ComputeTaskQualityCommand(f.Workspace, June)).AsTask()));
        var memberDelete = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new DeleteTaskQualityCommand(f.Workspace, June)).AsTask()));
        var future = await Throws<ValidationException>(() => f.As(f.Gina, m => m.Send(new ComputeTaskQualityCommand(f.Workspace, new DateOnly(2099, 1, 1))).AsTask()));
        return Expect(off?.Reason == "TASKS_FEATURE_DISABLED", $"list while off: {off?.Reason ?? "allowed"}")
            ?? Expect(offCompute?.Reason == "TASKS_FEATURE_DISABLED", $"compute while off: {offCompute?.Reason ?? "allowed"}")
            ?? Expect(memberCompute?.Reason == "IAM_PERMISSION_DENIED", $"member compute: {memberCompute?.Reason ?? "allowed"}")
            ?? Expect(memberDelete?.Reason == "IAM_PERMISSION_DENIED", $"member delete: {memberDelete?.Reason ?? "allowed"}")
            ?? Expect(future is not null, "a future month was computed");
    }

    private static async Task<string?> Metrics(RunsFixture f)
    {
        await SetAsync(f, TaskFeatures.Core, true);
        await SetAsync(f, TaskFeatures.Quality, true);
        var (frank, quinn) = await SeedAsync(f);
        var computed = await f.As(f.Gina, m => m.Send(new ComputeTaskQualityCommand(f.Workspace, new DateOnly(2026, 6, 17))).AsTask());
        var again = await f.As(f.Gina, m => m.Send(new ComputeTaskQualityCommand(f.Workspace, June)).AsTask());
        var admin = await f.As(f.Erin, m => m.Query(new ListTaskQualityQuery(f.Workspace, null, June, June)).AsTask());
        var mine = await f.As(f.Frank, m => m.Query(new ListTaskQualityQuery(f.Workspace, null, June, June)).AsTask());
        var other = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Query(new ListTaskQualityQuery(f.Workspace, quinn, June, June)).AsTask()));
        return Expect(computed.Month == June && computed.People >= 2 && again.Snapshots == computed.Snapshots, $"computed {computed.Month} {computed.Snapshots}/{again.Snapshots}")
            ?? Expect(admin.AllPeople && Same(admin, frank, FrankJune), $"admin sees Frank: {Describe(admin, frank)}")
            ?? Expect(Same(admin, quinn, QuinnJune), $"admin sees Quinn: {Describe(admin, quinn)}")
            ?? Expect(!mine.AllPeople && mine.OwnPersonId == frank && mine.Snapshots.All(s => s.PersonId == frank) && Same(mine, frank, FrankJune),
                $"member view: all={mine.AllPeople} people={string.Join(",", mine.Snapshots.Select(s => s.PersonId).Distinct())}")
            ?? Expect(other?.Reason == "TASKS_QUALITY_OWN_ONLY", $"member reads another person: {other?.Reason ?? "allowed"}");
    }

    private static async Task<string?> Pdf(RunsFixture f)
    {
        await SetAsync(f, TaskFeatures.Core, true);
        await SetAsync(f, TaskFeatures.Quality, true);
        await SetAsync(f, TaskFeatures.Reports, false);
        Dictionary<string, string> labels = new(StringComparer.Ordinal) { ["title"] = "Thống kê chất lượng", ["on_time_rate"] = "Đúng hạn" };
        var off = await Throws<ForbiddenException>(() => f.As(f.Erin, m => m.Send(new ExportTaskQualityPdfCommand(f.Workspace, null, June, June, labels)).AsTask()));
        await SetAsync(f, TaskFeatures.Reports, true);
        var bad = await Throws<ValidationException>(() => f.As(f.Erin, m => m.Send(new ExportTaskQualityPdfCommand(f.Workspace, null, June, June,
            new Dictionary<string, string> { ["<script>"] = "x" })).AsTask()));
        var (adminHtml, admin) = await CapturePdfAsync(f, f.Erin, labels);
        var (memberHtml, member) = await CapturePdfAsync(f, f.Frank, labels);
        return Expect(off?.Reason == "TASKS_FEATURE_DISABLED", $"reports off: {off?.Reason ?? "allowed"}")
            ?? Expect(bad is not null, "unknown label key accepted")
            ?? Expect(admin.ContentType == "application/pdf" && admin.FileId != Guid.Empty, $"admin file: {admin.ContentType}")
            ?? Expect(adminHtml.Contains(WebUtility.HtmlEncode("Thống kê chất lượng"), StringComparison.Ordinal)
                && adminHtml.Contains(WebUtility.HtmlEncode("Đúng hạn"), StringComparison.Ordinal) && adminHtml.Contains("Quinn", StringComparison.Ordinal)
                && adminHtml.Contains("60%", StringComparison.Ordinal) && adminHtml.Contains("2026-06", StringComparison.Ordinal), "admin table misses labels, Quinn or 60%")
            ?? Expect(member.FileId != Guid.Empty && memberHtml.Contains("60%", StringComparison.Ordinal) && !memberHtml.Contains("Quinn", StringComparison.Ordinal),
                "member table shows another person or misses own row");
    }

    private static async Task<(string Html, TaskExportResult File)> CapturePdfAsync(RunsFixture f, Guid user, Dictionary<string, string> labels)
    {
        var html = "";
        var original = f.Sandbox.Handler;
        f.Sandbox.Handler = request =>
        {
            using var reader = new StreamReader(request.InputStream, Encoding.UTF8);
            html = JsonNode.Parse(reader.ReadToEnd())?["html"]?.GetValue<string>() ?? "";
            var pdf = Convert.ToBase64String(Encoding.UTF8.GetBytes("%PDF-1.7\n%quality\n"));
            return new FakeResponse(200, Encoding.UTF8.GetBytes($$"""{"files":[{"name":"quality.pdf","media_type":"application/pdf","content":"{{pdf}}"}]}"""),
                "application/json");
        };
        try
        {
            var file = await f.As(user, m => m.Send(new ExportTaskQualityPdfCommand(f.Workspace, null, June, June, labels)).AsTask());
            return (html, file);
        }
        finally
        {
            f.Sandbox.Handler = original;
        }
    }

    private static async Task<string?> Worker(RunsFixture f)
    {
        await SetAsync(f, TaskFeatures.Core, true);
        await SetAsync(f, TaskFeatures.Quality, true);
        var person = (await f.As(f.Gina, m => m.Query(new ListTaskPeopleQuery(f.Workspace)).AsTask()))[0].Id;
        var current = new DateOnly(f.Get<IClock>().UtcNow.Year, f.Get<IClock>().UtcNow.Month, 1);
        var (purged, kept) = (current.AddMonths(-25), current.AddMonths(-24));
        await SqlAsync(f, """
            INSERT INTO tasks_quality.snapshots (workspace_id, person_id, month, metric, value, sample, computed_at)
            VALUES (@ws, @person, @purged, 'done_count', 7, 7, now()), (@ws, @person, @kept, 'done_count', 8, 8, now())
            """, ("ws", f.Workspace), ("person", person), ("purged", purged), ("kept", kept));
        var steps = f.Get<QualityWorkerSteps>();
        var (first, second) = (await steps.RunNextAsync(CancellationToken.None), await steps.RunNextAsync(CancellationToken.None));
        var months = (await f.As(f.Erin, m => m.Query(new ListTaskQualityQuery(f.Workspace, person, purged, current)).AsTask())).Snapshots.Select(s => s.Month).ToList();
        var schedule = await ScheduleAsync(f);
        await SetAsync(f, TaskFeatures.Quality, false);
        var off = await Throws<ForbiddenException>(() => f.As(f.Erin, m => m.Query(new ListTaskQualityQuery(f.Workspace, null, null, null)).AsTask()));
        var idle = await steps.RunNextAsync(CancellationToken.None);
        return Expect(first && !second, $"worker claims: {first}, {second}")
            ?? Expect(!months.Contains(purged) && months.Contains(kept), $"retention: {string.Join(",", months)}")
            ?? Expect(schedule is { Error: null } && schedule.Value.Next > f.Get<IClock>().UtcNow.AddHours(23), $"schedule: {schedule}")
            ?? Expect(off?.Reason == "TASKS_FEATURE_DISABLED" && !idle, $"after disabling: {off?.Reason ?? "allowed"}, worker ran {idle}");
    }

    private static async Task<(Guid Frank, Guid Quinn)> SeedAsync(RunsFixture f)
    {
        var (frank, quinn, frankLogin, quinnLogin) = await PeopleAsync(f);
        await TaskAsync(f, frank, At(6, 3), ("todo", "in_progress", At(6, 1, 10)), ("in_progress", "done", At(6, 2, 10)));
        await TaskAsync(f, frank, At(6, 7), ("todo", "in_progress", At(6, 3)), ("in_progress", "done", At(6, 5)), ("done", "in_progress", At(6, 6)),
            ("in_progress", "done", At(6, 8)));
        await TaskAsync(f, frank, null, ("todo", "done", At(6, 10, 12)));
        await TaskAsync(f, frank, At(6, 30), ("todo", "in_progress", At(6, 15)), ("in_progress", "done", At(6, 16, 12)), ("done", "in_progress", At(7, 2)));
        await TaskAsync(f, frank, At(6, 1), ("todo", "in_progress", At(5, 25)), ("in_progress", "done", At(5, 30)));
        await TaskAsync(f, frank, At(7, 5), ("todo", "done", At(7, 1)));
        await TaskAsync(f, frank, At(6, 20), ("todo", "done", At(6, 20, 15)));
        await TaskAsync(f, frank, At(6, 21, 9), ("todo", "done", At(6, 21, 10)));
        var deleted = await TaskAsync(f, frank, At(6, 25), ("todo", "done", At(6, 22)));
        await SqlAsync(f, "UPDATE tasks.items SET deleted_remote_at = @at WHERE workspace_id = @ws AND id = @id", ("at", At(6, 23)), ("ws", f.Workspace),
            ("id", deleted));
        await TaskAsync(f, quinn, null, ("todo", "done", At(6, 12)));
        await PullRequestsAsync(f, [(frankLogin, At(6, 4), 2), (frankLogin.ToUpperInvariant(), At(6, 20), 0), (frankLogin, At(7, 1), 5), (quinnLogin, At(6, 9), 1),
            ($"nobody-{Guid.CreateVersion7():N}"[..30], At(6, 9), 3)]);
        return (frank, quinn);
    }

    private static async Task<(Guid Frank, Guid Quinn, string FrankLogin, string QuinnLogin)> PeopleAsync(RunsFixture f)
    {
        var suffix = Guid.CreateVersion7().ToString("N")[^8..];
        var existing = (await f.As(f.Gina, m => m.Query(new ListTaskPeopleQuery(f.Workspace)).AsTask())).FirstOrDefault(p => p.UserId == f.Frank);
        var frankLogin = existing?.GithubLogin ?? $"frank-{suffix}";
        var frank = await f.As(f.Gina, m => m.Send(new LinkTaskPersonCommand(f.Workspace, existing?.Id, existing?.DisplayName ?? "Frank", existing?.Email, f.Frank,
            existing?.JiraAccountId, frankLogin)).AsTask());
        var quinnLogin = $"quinn-{suffix}";
        var quinn = await f.As(f.Gina, m => m.Send(new LinkTaskPersonCommand(f.Workspace, null, "Quinn", null, null, null, quinnLogin)).AsTask());
        return (frank, quinn, frankLogin, quinnLogin);
    }

    private static async Task<Guid> TaskAsync(RunsFixture f, Guid assignee, DateTimeOffset? due, params (string From, string To, DateTimeOffset At)[] moves)
    {
        var item = await f.As(f.Gina, m => m.Send(new CreateTaskItemCommand(f.Workspace, "Chất lượng " + Guid.CreateVersion7().ToString("N")[^6..], "", null, null, null,
            assignee, null, due, null, null, [])).AsTask());
        foreach (var (from, to, at) in moves)
            await SqlAsync(f, """
                INSERT INTO tasks.item_events (id, item_id, workspace_id, field, old, new, source, at)
                VALUES (@id, @item, @ws, 'status_category', to_jsonb(@old::text), to_jsonb(@new::text), 'copilot', @at)
                """, ("id", Guid.CreateVersion7()), ("item", item.Id), ("ws", f.Workspace), ("old", from), ("new", to), ("at", at));
        return item.Id;
    }

    private static async Task PullRequestsAsync(RunsFixture f, (string Author, DateTimeOffset MergedAt, int ChangesRounds)[] prs)
    {
        var (installation, repo) = (Random.Shared.NextInt64(1_000_000_000, 9_000_000_000), Guid.CreateVersion7());
        await SqlAsync(f, """
            INSERT INTO tasks_github.installations (workspace_id, installation_id, account_login, created_at) VALUES (@ws, @inst, 'quality-org', now());
            INSERT INTO tasks_github.repos (id, workspace_id, installation_id, owner, name, next_sync_at, created_at, updated_at)
            VALUES (@repo, @ws, @inst, @owner, 'svc', now() + interval '100 years', now(), now());
            """, ("ws", f.Workspace), ("inst", installation), ("repo", repo), ("owner", $"quality-{repo:N}"[..30]));
        for (var i = 0; i < prs.Length; i++)
            await SqlAsync(f, """
                INSERT INTO tasks_github.pull_requests (id, workspace_id, repo_id, number, title, head_ref, base_ref, head_sha, state, author_login, url,
                    github_updated_at, merged_at, synced_at)
                VALUES (@pr, @ws, @repo, @number, 'quality', 'feature', 'main', 'sha', 'merged', @author, 'https://example.invalid', @at, @at, now());
                INSERT INTO tasks_github.reviews (id, workspace_id, pr_id, source, author, verdict, body, submitted_at, created_at)
                SELECT gen_random_uuid(), @ws, @pr, 'github', 'reviewer', CASE WHEN n <= @rounds THEN 'changes' ELSE 'approve' END, '', @at, now()
                FROM generate_series(1, @rounds + 1) AS n;
                """, ("pr", Guid.CreateVersion7()), ("ws", f.Workspace), ("repo", repo), ("number", i + 1), ("author", prs[i].Author), ("at", prs[i].MergedAt),
                ("rounds", prs[i].ChangesRounds));
    }

    private static async Task<(DateTimeOffset Next, string? Error)?> ScheduleAsync(RunsFixture f)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT next_run_at, last_error FROM tasks_quality.schedules WHERE workspace_id = @ws AND lease_id IS NULL", conn);
        cmd.Parameters.AddWithValue("ws", f.Workspace);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? (r.GetFieldValue<DateTimeOffset>(0), r.IsDBNull(1) ? null : r.GetString(1)) : null;
    }

    private static async Task SqlAsync(RunsFixture f, string sql, params (string Name, object Value)[] parameters)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        foreach (var (name, value) in parameters) cmd.Parameters.AddWithValue(name, value);
        await cmd.ExecuteNonQueryAsync();
    }

    private static Task SetAsync(RunsFixture f, string feature, bool enabled) =>
        f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, feature, enabled, "")).AsTask());

    private static bool Same(TaskQualityList list, Guid person, (string Metric, decimal Value, int Sample)[] expected) =>
        list.Snapshots.Where(s => s.PersonId == person).OrderBy(s => s.Metric, StringComparer.Ordinal).Select(s => (s.Metric, s.Value, s.Sample))
            .SequenceEqual(expected);

    private static string Describe(TaskQualityList list, Guid person) =>
        string.Join(", ", list.Snapshots.Where(s => s.PersonId == person).Select(s => $"{s.Metric}={s.Value}/{s.Sample}"));

    private static DateTimeOffset At(int month, int day, int hour = 0) => new(2026, month, day, hour, 0, 0, TimeSpan.Zero);

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
