using Copilot.Cqrs;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.People;
using Copilot.Modules.Tasks.Policies;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_disabled_when_admin_switches_policy_off", () => Gate(f));
        yield return new("tasks_member_creates_updates_reads_with_history", () => MemberFlow(f));
        yield return new("tasks_outsider_denied", () => Outsider(f));
        foreach (var s in TasksCoreFixScenarios.All(f)) yield return s;
        foreach (var s in TasksReportsFixScenarios.All(f)) yield return s;
        foreach (var s in TasksW10SprintsScenarios.All(f)) yield return s;
        foreach (var s in TasksW11SettingsScenarios.All(f)) yield return s;
        foreach (var s in TasksW12DefaultsScenarios.All(f)) yield return s;
    }

    private static async Task<string?> Gate(RunsFixture f)
    {
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.Core, false, "")).AsTask());
        var disabled = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Query(new ListTaskItemsQuery(f.Workspace, null, null, null, null, 10)).AsTask()));
        var memberSet = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.Core, true, "")).AsTask()));
        var badFeature = await Throws<ValidationException>(() => f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, "tasks-nope", true, "")).AsTask()));
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.Core, true, """{"note":"scenario"}""")).AsTask());
        var policies = await f.As(f.Frank, m => m.Query(new ListTaskPoliciesQuery(f.Workspace)).AsTask());
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.Jira, false, "")).AsTask());
        var jiraOff = await Throws<ForbiddenException>(() => f.InScope(f.Gina, async sp =>
        {
            await sp.GetRequiredService<TaskPolicies>().RequireEnabledAsync(f.Workspace, TaskFeatures.Jira, CancellationToken.None);
            return true;
        }));
        return Expect(disabled?.Reason == "TASKS_FEATURE_DISABLED", $"disabled core: {disabled?.Reason ?? "allowed"}")
            ?? Expect(memberSet?.Reason == "IAM_PERMISSION_DENIED", $"member SetTaskPolicy: {memberSet?.Reason ?? "allowed"}")
            ?? Expect(badFeature is not null, "unknown feature accepted")
            ?? Expect(policies.Count == TaskFeatures.All.Length && policies.Single(p => p.Feature == TaskFeatures.Core) is { Enabled: true, Settings: var s }
                && s.Contains("scenario", StringComparison.Ordinal), $"policies: {string.Join(",", policies.Select(p => $"{p.Feature}={p.Enabled}"))}")
            ?? Expect(jiraOff?.Reason == "TASKS_FEATURE_DISABLED", $"feature switched off: {jiraOff?.Reason ?? "allowed"}");
    }

    private static async Task<string?> MemberFlow(RunsFixture f)
    {
        var frankPerson = await f.As(f.Gina, m => m.Send(new LinkTaskPersonCommand(f.Workspace, null, "Frank", "frank@copilot.local", f.Frank, "acc-frank", "frank-gh")).AsTask());
        var memberLink = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new LinkTaskPersonCommand(f.Workspace, null, "X", null, null, null, null)).AsTask()));
        var created = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(f.Workspace, "  Viết tài liệu quản lý task ", "Mô tả", null, null, null, frankPerson,
            "High", null, 3600, 3m, ["docs", "docs", " p1 "])).AsTask());
        var updated = await f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(f.Workspace, created.Id, created.Version,
            new TaskItemFields { Status = "In Progress", StatusCategory = "in_progress", StoryPoints = new(3.00m), Priority = new(null) })).AsTask());
        var stale = await Throws<ConcurrencyConflictException>(() => f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(f.Workspace, created.Id, created.Version,
            new TaskItemFields { Title = "cũ" })).AsTask()));
        var read = await f.As(f.Frank, m => m.Query(new GetTaskItemQuery(f.Workspace, created.Id)).AsTask());
        var list = await f.As(f.Frank, m => m.Query(new ListTaskItemsQuery(f.Workspace, null, "In Progress", frankPerson, null, 10)).AsTask());
        var events = await f.As(f.Frank, m => m.Query(new ListTaskItemEventsQuery(f.Workspace, created.Id, 50)).AsTask());
        var updates = events.Where(e => e.At == updated.UpdatedAt).Select(e => e.Field).Order().ToArray();
        return Expect(memberLink is not null, "a member linked a person")
            ?? Expect(created is { Key: ['T', '-', ..], Title: "Viết tài liệu quản lý task", Version: 1, Status: "To Do" } && created.ReporterPersonId == frankPerson
                && created.Labels.SequenceEqual(["docs", "p1"]), $"created: {created.Key} '{created.Title}' labels={string.Join("|", created.Labels)} reporter={created.ReporterPersonId}")
            ?? Expect(updated is { Version: 2, Status: "In Progress", Priority: null, StoryPoints: 3m }, $"updated: v{updated.Version} {updated.Status} {updated.Priority}")
            ?? Expect(stale is not null, "a stale version was accepted")
            ?? Expect(read.Version == 2 && list.Any(i => i.Id == created.Id), $"read v{read.Version}, listed {list.Count}")
            ?? Expect(updates.SequenceEqual(["priority", "status", "status_category"]) && events.All(e => e.Source == "copilot" && e.ActorPersonId == frankPerson),
                $"update events: {string.Join(",", updates)}; all: {string.Join(",", events.Select(e => $"{e.Field}:{e.Source}:{e.ActorPersonId}"))}");
    }

    private static async Task<string?> Outsider(RunsFixture f)
    {
        var outsider = Guid.CreateVersion7();
        await using (var conn = new NpgsqlConnection(f.Connection))
        {
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand("INSERT INTO iam.users (id, email, name, is_instance_admin, created_at) VALUES (@id, @email, 'Olga', false, now())", conn);
            cmd.Parameters.AddWithValue("id", outsider);
            cmd.Parameters.AddWithValue("email", $"olga-{outsider:N}@copilot.local");
            await cmd.ExecuteNonQueryAsync();
        }
        var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(f.Workspace, "Bí mật", "", null, null, null, null, null, null, null, null, [])).AsTask());
        var read = await Throws<ForbiddenException>(() => f.As(outsider, m => m.Query(new GetTaskItemQuery(f.Workspace, item.Id)).AsTask()));
        var write = await Throws<ForbiddenException>(() => f.As(outsider, m => m.Send(new UpdateTaskItemCommand(f.Workspace, item.Id, null,
            new TaskItemFields { Title = "đổi" })).AsTask()));
        var list = await Throws<ForbiddenException>(() => f.As(outsider, m => m.Query(new ListTaskItemsQuery(f.Workspace, null, null, null, null, 10)).AsTask()));
        return Expect(read?.Reason == "IAM_PERMISSION_DENIED", $"outsider read: {read?.Reason ?? "allowed"}")
            ?? Expect(write?.Reason == "IAM_PERMISSION_DENIED", $"outsider write: {write?.Reason ?? "allowed"}")
            ?? Expect(list?.Reason == "IAM_PERMISSION_DENIED", $"outsider list: {list?.Reason ?? "allowed"}");
    }

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
