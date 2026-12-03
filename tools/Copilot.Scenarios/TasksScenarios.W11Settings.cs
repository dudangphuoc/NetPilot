using Copilot.Cqrs;
using Copilot.Modules.Identity.RoleMatrixAdmin;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.GitHub.Settings;
using Copilot.Modules.Tasks.Jira.Connections;
using Copilot.Modules.Tasks.Policies;
using Npgsql;
using static Copilot.Scenarios.TasksGitHubScenarios;

namespace Copilot.Scenarios;

public static class TasksW11SettingsScenarios
{
    private const string Role = "tasks-lead";
    private const string Secret = "w11-settings-webhook-secret-0123456789";

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        var workspace = Guid.CreateVersion7();
        var lead = Guid.CreateVersion7();
        yield return new("tasks_w11_settings_tasks_admin_without_workspace_admin", () => LeadSaves(f, workspace, lead));
        yield return new("tasks_w11_settings_member_blocked", () => MemberBlocked(f, workspace));
    }

    private static async Task<string?> LeadSaves(RunsFixture f, Guid workspace, Guid lead)
    {
        await SeedAsync(f, workspace, lead);
        foreach (var feature in new[] { TaskFeatures.Core, TaskFeatures.Jira, TaskFeatures.GitHub })
            await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(workspace, feature, true, "")).AsTask());
        await using var jira = new FakeJira().Start();
        var connection = TasksJiraScenarios.Connection(f, jira) with { WorkspaceId = workspace, Name = "Lead Jira", Enabled = false, WebhookSecret = Secret };
        var id = await f.As(lead, m => m.Send(connection).AsTask());
        var listed = await f.As(lead, m => m.Query(new ListJiraConnectionsQuery(workspace)).AsTask());
        await f.As(lead, m => m.Send(new SetTaskPolicyCommand(workspace, TaskFeatures.Jira, true, """{"conflict":"jira_wins"}""")).AsTask());
        var policies = await f.As(lead, m => m.Query(new ListTaskPoliciesQuery(workspace)).AsTask());
        var github = await f.As(lead, m => m.Send(new SaveTaskGitHubSettingsCommand(workspace, "token", FakeGitHub.PatPrefix + "hana", Secret)).AsTask());
        var test = await f.As(lead, m => m.Query(new TestTaskGitHubConnectionQuery(workspace)).AsTask());
        var conflict = policies.FirstOrDefault(p => p.Feature == TaskFeatures.Jira)?.Settings ?? "";
        return Expect(listed.Any(c => c.Id == id && c.Name == "Lead Jira" && c.HasWebhookSecret), $"lead's Jira connection: {listed.Count}")
            ?? Expect(conflict.Contains("jira_wins", StringComparison.Ordinal), $"conflict policy: {conflict}")
            ?? Expect(github is { Mode: "token", TokenSaved: true, TokenLogin: "hana", WebhookSecretSaved: true }, $"lead's GitHub token: {github}")
            ?? Expect(test is { Ok: true, Account: "hana" }, $"lead's connection test: {test.Ok} {test.Account} {string.Join(";", test.Problems)}");
    }

    private static async Task<string?> MemberBlocked(RunsFixture f, Guid workspace)
    {
        await using var jira = new FakeJira().Start();
        var connection = TasksJiraScenarios.Connection(f, jira) with { WorkspaceId = workspace, Name = "Member Jira", Enabled = false };
        var saveJira = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(connection).AsTask()));
        var conflict = await Throws<ForbiddenException>(() =>
            f.As(f.Frank, m => m.Send(new SetTaskPolicyCommand(workspace, TaskFeatures.Jira, true, """{"conflict":"copilot_wins"}""")).AsTask()));
        var token = await Throws<ForbiddenException>(() =>
            f.As(f.Frank, m => m.Send(new SaveTaskGitHubSettingsCommand(workspace, "token", FakeGitHub.PatPrefix + "frank", Secret)).AsTask()));
        var test = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Query(new TestTaskGitHubConnectionQuery(workspace)).AsTask()));
        var settings = await f.As(f.Frank, m => m.Query(new GetTaskGitHubSettingsQuery(workspace)).AsTask());
        return Expect(saveJira?.Reason == "IAM_PERMISSION_DENIED", $"member saved Jira: {saveJira?.Reason ?? "allowed"}")
            ?? Expect(conflict?.Reason == "IAM_PERMISSION_DENIED", $"member changed the conflict policy: {conflict?.Reason ?? "allowed"}")
            ?? Expect(token?.Reason == "IAM_PERMISSION_DENIED", $"member saved a GitHub token: {token?.Reason ?? "allowed"}")
            ?? Expect(test?.Reason == "IAM_PERMISSION_DENIED", $"member tested the connection: {test?.Reason ?? "allowed"}")
            ?? Expect(settings.TokenLogin == "hana", $"member's attempt changed settings: {settings.TokenLogin}");
    }

    private static async Task SeedAsync(RunsFixture f, Guid workspace, Guid lead)
    {
        await f.As(f.Gina, m => m.Send(new CreateRoleCommand(Role, "Tasks lead", "member")).AsTask(), instanceAdmin: true);
        await f.As(f.Gina, m => m.Send(new SetRolePermissionCommand(Role, "tasks.admin", true)).AsTask(), instanceAdmin: true);
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO iam.users (id, email, name, is_instance_admin, created_at) VALUES (@lead, 'hana@copilot.local', 'Hana', false, now());
            INSERT INTO iam.workspaces (id, slug, name, created_at) VALUES (@ws, 'runs-ws-w11-settings', 'Settings', now());
            INSERT INTO iam.members (workspace_id, user_id, role, created_at) VALUES (@ws, @gina, 'admin', now()), (@ws, @lead, @role, now()), (@ws, @frank, 'member', now());
            """, conn);
        foreach (var (name, id) in new[] { ("ws", workspace), ("gina", f.Gina), ("lead", lead), ("frank", f.Frank) }) cmd.Parameters.AddWithValue(name, id);
        cmd.Parameters.AddWithValue("role", Role);
        await cmd.ExecuteNonQueryAsync();
    }
}
