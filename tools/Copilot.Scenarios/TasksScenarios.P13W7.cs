using Copilot.Cqrs;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Portfolio;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tasks.Quality.Portfolio;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksP13W7Scenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p13w7_members_only_admin_projects", () => Run(f, Members));
        yield return new("tasks_p13w7_items_follow_membership", () => Run(f, Items));
        yield return new("tasks_p13w7_bulk_role_needs_admin_everywhere", () => Run(f, BulkRole));
        yield return new("tasks_p13w7_bulk_remove_skips_owner", () => Run(f, BulkRemove));
        yield return new("tasks_p13w7_bulk_invite_creates_invites", () => Run(f, BulkInvite));
        yield return new("tasks_p13w7_performance_two_weeks", () => Run(f, Performance));
    }

    private sealed record Setup(ProjectDetailRow P1, ProjectDetailRow P2, ProjectDetailRow P3, ProjectDetailRow P4);

    private static async Task<string?> Run(RunsFixture f, Func<RunsFixture, Setup, Task<string?>> body)
    {
        var p1 = await CreateAsync(f, f.Frank);
        var p2 = await CreateAsync(f, f.Frank);
        var p3 = await CreateAsync(f, f.Gina);
        var p4 = await CreateAsync(f, f.Gina);
        try
        {
            await ProjectJoin.AddMemberAsync(f, f.Gina, f.Frank, p3.Id, "frank@copilot.local", "read");
            await ProjectJoin.AddMemberAsync(f, f.Frank, f.Erin, p1.Id, "erin@copilot.local", "write");
            return await body(f, new(p1, p2, p3, p4));
        }
        finally
        {
            await DeleteProjectAsync(f, f.Frank, p1);
            await DeleteProjectAsync(f, f.Frank, p2);
            await DeleteProjectAsync(f, f.Gina, p3);
            await DeleteProjectAsync(f, f.Gina, p4);
        }
    }

    private static async Task<string?> Members(RunsFixture f, Setup s)
    {
        var members = await f.As(f.Frank, m => m.Query(new ListPortfolioMembersQuery(false)).AsTask());
        var projects = members.Select(x => x.ProjectId).ToHashSet();
        var erin = members.FirstOrDefault(x => x.UserId == f.Erin && x.ProjectId == s.P1.Id);
        return Expect(projects.Contains(s.P1.Id) && projects.Contains(s.P2.Id), "P1 or P2 missing from the member list")
            ?? Expect(!projects.Contains(s.P3.Id) && !projects.Contains(s.P4.Id), "member list shows P3 or P4")
            ?? Expect(erin is { Role: "write", Status: "active" } && erin.Email == "erin@copilot.local", $"Erin in P1: {erin}");
    }

    private static async Task<string?> Items(RunsFixture f, Setup s)
    {
        var ids = new Dictionary<Guid, Guid>();
        foreach (var (p, owner) in new[] { (s.P1, f.Frank), (s.P2, f.Frank), (s.P3, f.Gina), (s.P4, f.Gina) })
            ids[p.Id] = (await f.As(owner, m => m.Send(new CreateTaskItemCommand(p.WorkspaceId, $"Việc {p.Key}", "", p.Id, null, null, null, null, null, null, null, []))
                .AsTask())).Id;
        var all = await f.As(f.Frank, m => m.Query(new ListPortfolioItemsQuery([], "", "", "", null, null)).AsTask());
        var p4 = await f.As(f.Frank, m => m.Query(new ListPortfolioItemsQuery([s.P4.Id], "", "", "", null, null)).AsTask());
        var seen = all.Select(i => i.Id).ToHashSet();
        var p3 = all.FirstOrDefault(i => i.Id == ids[s.P3.Id]);
        return Expect(seen.Contains(ids[s.P1.Id]) && seen.Contains(ids[s.P2.Id]) && seen.Contains(ids[s.P3.Id]), "items of P1-P3 missing")
            ?? Expect(!seen.Contains(ids[s.P4.Id]), "item of P4 listed")
            ?? Expect(p3 is { Writable: false } && p3.ProjectKey == s.P3.Key, $"P3 item: {p3}")
            ?? Expect(p4.Count == 0, $"project_ids = [P4] returned {p4.Count} items");
    }

    private static async Task<string?> BulkRole(RunsFixture f, Setup s)
    {
        var denied = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new BulkSetRoleCommand([f.Erin], [s.P1.Id, s.P3.Id], "read")).AsTask()));
        var after = await ScalarAsync<string>(f, $"SELECT role FROM tasks.project_members WHERE project_id = '{s.P1.Id}' AND user_id = @id", f.Erin);
        var ok = await f.As(f.Frank, m => m.Send(new BulkSetRoleCommand([f.Erin, f.Gina], [s.P1.Id], "admin")).AsTask());
        var changed = await ScalarAsync<string>(f, $"SELECT role FROM tasks.project_members WHERE project_id = '{s.P1.Id}' AND user_id = @id", f.Erin);
        return Expect(denied?.Reason == "TASKS_PROJECT_ROLE", $"P3 role change: {denied?.Reason ?? "allowed"}")
            ?? Expect(after == "write", $"Erin role after the denied call: {after}")
            ?? Expect(ok.Applied.Count == 1 && ok.Skipped.SingleOrDefault()?.Reason == PortfolioBulkResult.NotMember && changed == "admin",
                $"applied {ok.Applied.Count}, skipped {string.Join(",", ok.Skipped.Select(x => x.Reason))}, role {changed}");
    }

    private static async Task<string?> BulkRemove(RunsFixture f, Setup s)
    {
        var result = await f.As(f.Frank, m => m.Send(new BulkRemoveCommand([f.Frank, f.Erin], [s.P1.Id, s.P4.Id])).AsTask());
        var left = await ScalarAsync<long>(f, $"SELECT count(*) FROM tasks.project_members WHERE project_id = '{s.P1.Id}' AND user_id = @id", f.Erin);
        var owner = await ScalarAsync<string>(f, $"SELECT role FROM tasks.project_members WHERE project_id = '{s.P1.Id}' AND user_id = @id", f.Frank);
        return Expect(result.Skipped.Any(x => x.UserId == f.Frank && x.Reason == PortfolioBulkResult.Owner), "owner not in skipped")
            ?? Expect(result.Applied.Count == 1 && result.Applied[0].UserId == f.Erin, $"applied {result.Applied.Count}")
            ?? Expect(result.Applied.Concat(result.Skipped).All(x => x.ProjectId == s.P1.Id), "P4 was touched")
            ?? Expect(left == 0 && owner == "owner", $"Erin rows {left}, Frank role {owner}");
    }

    private static async Task<string?> BulkInvite(RunsFixture f, Setup s)
    {
        var email = $"p13w7-{Guid.CreateVersion7().ToString("N")[^8..]}@scenario.test";
        var bad = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new BulkInviteCommand(
            [new("Người mới", email), new("", "khong-phai-email")], [s.P1.Id], "write")).AsTask()));
        var result = await f.As(f.Frank, m => m.Send(new BulkInviteCommand([new("Người mới", email), new("Erin", "erin@copilot.local")], [s.P1.Id, s.P2.Id],
            "write")).AsTask());
        var invites = await ScalarAsync<long>(f, $"SELECT count(*) FROM tasks.project_invites WHERE email = '{email}' AND project_id IN ('{s.P1.Id}', '{s.P2.Id}') AND accepted_at IS NULL AND @id IS NOT NULL", f.Frank);
        var members = await ScalarAsync<long>(f, $"SELECT count(*) FROM tasks.project_members pm JOIN iam.users u ON u.id = pm.user_id WHERE u.email = '{email}' AND @id IS NOT NULL", f.Frank);
        return Expect(bad is not null && bad.Metadata.ContainsKey("invitees[1].name") && bad.Metadata.ContainsKey("invitees[1].email"),
                   $"bad row: {(bad is null ? "accepted" : string.Join(",", bad.Metadata.Keys))}")
            ?? Expect(result.Skipped.Count == 1 && result.Skipped[0] is { Reason: PortfolioBulkResult.AlreadyMember } sk && sk.ProjectId == s.P1.Id,
                $"skipped {string.Join(",", result.Skipped.Select(x => x.Reason))}")
            ?? Expect(result.Applied.Count == 3 && invites == 2 && members == 0, $"applied {result.Applied.Count}, invites {invites}, members {members}");
    }

    private static async Task<string?> Performance(RunsFixture f, Setup s)
    {
        var now = f.Get<Copilot.Security.IClock>().UtcNow;
        var a = await DoneAsync(f, s.P1, "Xong tuần này", now.AddDays(-5), now.AddDays(-3));
        var b = await DoneAsync(f, s.P1, "Xong tuần trước", now.AddDays(-12), now.AddDays(-10));
        await DoneAsync(f, s.P1, "Xong từ lâu", now.AddDays(-40), now.AddDays(-30));
        var other = await DoneAsync(f, s.P4, "Của P4", now.AddDays(-4), now.AddDays(-2));
        var from = DateOnly.FromDateTime(now.UtcDateTime).AddDays(-14);
        var to = DateOnly.FromDateTime(now.UtcDateTime).AddDays(1);
        var filter = new PortfolioPerformanceFilter("team", "week", from, to, [s.P1.Id, s.P4.Id]);
        var data = await f.As(f.Frank, m => m.Query(new GetPortfolioPerformanceQuery(filter)).AsTask());
        var throughput = data.Rows.Where(r => r.GroupKey == s.P1.Id.ToString()).Sum(r => r.Throughput);
        var cycle = data.Rows.Where(r => r.GroupKey == s.P1.Id.ToString()).Select(r => r.CycleTimeMedianHours).ToList();
        var tooLong = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Query(new GetPortfolioPerformanceQuery(filter with { From = to.AddDays(-200) })).AsTask()));
        var csv = await f.As(f.Frank, m => m.Query(new ExportPortfolioPerformanceCsvQuery(filter)).AsTask());
        var text = System.Text.Encoding.UTF8.GetString(csv.Content).TrimStart('﻿');
        var pdf = await f.As(f.Frank, m => m.Send(new ExportPortfolioPerformancePdfCommand(filter)).AsTask());
        return Expect(throughput == 2, $"P1 throughput {throughput}, rows {data.Rows.Count} (items {a}, {b})")
            ?? Expect(cycle.All(c => Math.Abs(c - 48) < 0.1), $"cycle times {string.Join(",", cycle)}")
            ?? Expect(data.Rows.All(r => r.GroupKey != s.P4.Id.ToString()), $"P4 ({other}) counted")
            ?? Expect(tooLong is not null, "200 days accepted")
            ?? Expect(text.StartsWith(ExportPortfolioPerformanceCsvQueryHandler.Header + "\r\n", StringComparison.Ordinal) && text.Contains(s.P1.Key, StringComparison.Ordinal),
                $"csv: {text[..Math.Min(200, text.Length)]}")
            ?? Expect(pdf.FileId != Guid.Empty && pdf.ContentType == "application/pdf", $"pdf: {pdf}");
    }

    private static async Task<Guid> DoneAsync(RunsFixture f, ProjectDetailRow p, string title, DateTimeOffset started, DateTimeOffset done)
    {
        var owner = p.CreatedBy;
        var item = await f.As(owner, m => m.Send(new CreateTaskItemCommand(p.WorkspaceId, title, "", p.Id, null, null, null, null, null, null, null, [])).AsTask());
        await ExecAsync(f, $"""
            UPDATE tasks.items SET status_category = 'done', status = 'Done' WHERE workspace_id = '{p.WorkspaceId}' AND id = @id;
            INSERT INTO tasks.item_events (id, item_id, workspace_id, field, old, new, source, at) VALUES
              (gen_random_uuid(), @id, '{p.WorkspaceId}', 'status_category', '"todo"', '"in_progress"', 'copilot', '{started:O}'),
              (gen_random_uuid(), @id, '{p.WorkspaceId}', 'status_category', '"in_progress"', '"done"', 'copilot', '{done:O}');
            """, item.Id);
        return item.Id;
    }

    private static Task<ProjectDetailRow> CreateAsync(RunsFixture f, Guid owner) =>
        f.As(owner, m => m.Send(new CreateTaskProjectCommand("V" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant(), "Dự án tổng quan", "P13W7")).AsTask());

    private static async Task DeleteProjectAsync(RunsFixture f, Guid owner, ProjectDetailRow project)
    {
        await f.As(owner, m => m.Send(new DeleteTaskProjectCommand(project.Id)).AsTask());
        await ExecAsync(f, """
            DELETE FROM tasks.project_access_audit WHERE project_id = @id;
            DELETE FROM tasks.project_join_requests WHERE project_id = @id;
            DELETE FROM tasks.project_invites WHERE project_id = @id;
            """, project.Id);
    }

    private static async Task ExecAsync(RunsFixture f, string sql, Guid id)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<T> ScalarAsync<T>(RunsFixture f, string sql, Guid id)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", id);
        return (T)(await cmd.ExecuteScalarAsync())!;
    }

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
