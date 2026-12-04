using System.Text;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.GitHub.Global;
using Copilot.Modules.Tasks.GitHub.Prs;
using Copilot.Modules.Tasks.GitHub.Repos;
using Copilot.Modules.Tasks.GitHub.Sync;
using Copilot.Modules.Tasks.GitHub.Webhooks;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Global;
using Copilot.Modules.Tasks.Jira.Webhooks;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tools.Catalog;
using Copilot.Modules.Tools.Global;
using Copilot.Security;
using Npgsql;
using static Copilot.Scenarios.TasksGitHubScenarios;

namespace Copilot.Scenarios;

public static class TasksP13W2Scenarios
{
    private const string JiraSecret = "p13w2-jira-global-secret-0123456789";
    private const string GitHubSecret = "p13w2-github-global-secret-0123456789";
    private const int Number = 9301;
    private const string Sha = "9301000000000000000000000000000000009301";

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p13w2_global_jira_needs_integrations_admin", () => AdminOnly(f));
        yield return new("tasks_p13w2_jira_global_webhook_routes_by_project_key", () => JiraRouting(f));
        yield return new("tasks_p13w2_github_global_webhook_routes_by_bound_repo", () => GitHubRouting(f));
        yield return new("tasks_p13w2_legacy_jira_connection_migrated", () => Migrated(f));
    }

    public static IEnumerable<Scenario> Mcp(AgentsFixture f)
    {
        yield return new("tasks_p13w2_global_mcp_only_in_linked_workspace", () => McpLinked(f));
    }

    private static async Task<string?> AdminOnly(RunsFixture f)
    {
        await using var jira = new FakeJira().Start();
        Guid? id = null;
        try
        {
            var plain = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(Global(jira)).AsTask()));
            await IntegrationsCleanup.FlagAsync(f.Connection, f.Erin, true);
            id = await f.As(f.Erin, m => m.Send(Global(jira)).AsTask());
            var asMember = (await f.As(f.Frank, m => m.Query(new ListGlobalJiraConnectionsQuery()).AsTask())).Single(g => g.Id == id);
            var asAdmin = (await f.As(f.Erin, m => m.Query(new ListGlobalJiraConnectionsQuery()).AsTask())).Single(g => g.Id == id);
            return Expect(plain?.Reason == "TASKS_INTEGRATIONS_ADMIN", $"plain user saved a global connection: {plain?.Reason ?? "allowed"}")
                ?? Expect(asMember is { AuthEmail: "" } && asMember.BaseUrl == jira.BaseUrl, $"non-admin listing: {asMember}")
                ?? Expect(asAdmin.AuthEmail == jira.Email, $"integrations admin listing: {asAdmin}");
        }
        finally
        {
            await IntegrationsCleanup.FlagAsync(f.Connection, f.Erin, false);
            await IntegrationsCleanup.JiraAsync(f.Connection, [], id is { } g ? [g] : []);
        }
    }

    private static async Task<string?> JiraRouting(RunsFixture f)
    {
        await using var jira = new FakeJira().Start();
        var issue = jira.Add("PAA", "Việc của dự án một");
        jira.Add("PBB", "Việc của dự án hai");
        var (p1, p2) = (await CreateAsync(f, "Q"), await CreateAsync(f, "Q"));
        Guid global = Guid.Empty;
        try
        {
            global = await f.As(f.Gina, m => m.Send(Global(jira)).AsTask(), instanceAdmin: true);
            await f.As(f.Gina, m => m.Send(Bind(p1, global, "PAA")).AsTask());
            await f.As(f.Gina, m => m.Send(Bind(p2, global, "PBB")).AsTask());
            var body = Body(issue.Id, "PAA");
            var forged = await Throws<UnauthenticatedException>(() => f.Anonymous(m => m.Send(new ReceiveGlobalJiraWebhookCommand(global, body,
                JiraSignature.Sign("wrong-secret-0123456789", body))).AsTask()));
            var queuedAfterForged = await CountAsync(f, "SELECT count(*) FROM tasks_jira.inbox WHERE workspace_id = ANY(@ws)", p1.WorkspaceId, p2.WorkspaceId);
            var routed = await f.Anonymous(m => m.Send(new ReceiveGlobalJiraWebhookCommand(global, body, JiraSignature.Sign(JiraSecret, body))).AsTask());
            var one = await CountAsync(f, "SELECT count(*) FROM tasks_jira.inbox WHERE workspace_id = ANY(@ws)", p1.WorkspaceId);
            var two = await CountAsync(f, "SELECT count(*) FROM tasks_jira.inbox WHERE workspace_id = ANY(@ws)", p2.WorkspaceId);
            await TasksJiraSyncScenarios.DrainAsync(f);
            return Expect(forged?.Reason == "TASKS_JIRA_WEBHOOK_SIGNATURE" && queuedAfterForged == 0, $"forged webhook: {forged?.Reason ?? "accepted"}, queued {queuedAfterForged}")
                ?? Expect(routed == 1, $"webhook reached {routed} projects")
                ?? Expect(one == 1, $"project one queued {one} events")
                ?? Expect(two == 0, $"project two queued {two} events");
        }
        finally
        {
            await DeleteAsync(f, f.Gina, p1, p2);
            await IntegrationsCleanup.JiraAsync(f.Connection, [p1.WorkspaceId, p2.WorkspaceId], [global]);
        }
    }

    private static async Task<string?> GitHubRouting(RunsFixture f)
    {
        var (p1, p2) = (await CreateAsync(f, "H"), await CreateAsync(f, "H"));
        Guid global = Guid.Empty;
        try
        {
            global = await GitHubConnect.SaveGlobalAsync(f, p1.WorkspaceId, GitHubConnect.App(f, GitHubSecret));
            await f.As(f.Gina, m => m.Send(new SetProjectGitHubCommand(p1.Id, global)).AsTask());
            await f.As(f.Gina, m => m.Send(new SetProjectGitHubCommand(p2.Id, global)).AsTask());
            await ConnectAsync(f, f.Gina, "gina-p13w2", p1.WorkspaceId);
            await f.As(f.Gina, m => m.Send(new SaveTaskGitHubRepoCommand(p1.WorkspaceId, FakeGitHub.Installation, FakeGitHub.Owner, FakeGitHub.Repo)).AsTask());
            var item = await f.As(f.Gina, m => m.Send(new CreateTaskItemCommand(p1.WorkspaceId, "PR toàn cục", "", p1.Id, null, null, null, null, null, null, null,
                [])).AsTask());
            f.GitHub.AddPull(Number, $"{item.Key}: p13w2", "feat/p13w2", Sha);
            var payload = f.GitHub.Envelope();
            payload["action"] = "opened";
            payload["pull_request"] = f.GitHub.PullJson(Number);
            var body = Encoding.UTF8.GetBytes(payload.ToJsonString());
            var forged = await Throws<UnauthenticatedException>(() => f.Anonymous(m => m.Send(new ReceiveGlobalGitHubWebhookCommand("pull_request", "p13w2-forged",
                WebhookSignature.Sign("wrong-secret-0123456789", body), body, global)).AsTask()));
            await f.Anonymous(m => m.Send(new ReceiveGlobalGitHubWebhookCommand("pull_request", "p13w2-" + Guid.CreateVersion7().ToString("N"),
                WebhookSignature.Sign(GitHubSecret, body), body, global)).AsTask());
            while (await f.Get<GitHubWorkerSteps>().ApplyNextDeliveryAsync(CancellationToken.None)) { }
            var mine = await f.As(f.Gina, m => m.Query(new ListTaskPrsQuery(p1.WorkspaceId, item.Id)).AsTask());
            var other = await f.As(f.Gina, m => m.Query(new ListWorkspaceTaskPrsQuery(p2.WorkspaceId, "", 500)).AsTask());
            return Expect(forged?.Reason == "TASKS_GITHUB_WEBHOOK_SIGNATURE", $"forged webhook: {forged?.Reason ?? "accepted"}")
                ?? Expect(mine.Any(p => p.Number == Number), $"project one PRs: {string.Join(",", mine.Select(p => p.Number))}")
                ?? Expect(other.Count == 0, $"project two received {other.Count} PRs");
        }
        finally
        {
            await DeleteAsync(f, f.Gina, p1, p2);
            await IntegrationsCleanup.GitHubAsync(f.Connection, [p1.WorkspaceId, p2.WorkspaceId], [global]);
        }
    }

    private static async Task<string?> Migrated(RunsFixture f)
    {
        await using var jira = new FakeJira().Start();
        var p = await CreateAsync(f, "M");
        var legacy = Guid.CreateVersion7();
        Guid? global = null;
        try
        {
            var box = f.Get<SecretBox>();
            await using (var conn = new NpgsqlConnection(f.Connection))
            {
                await conn.OpenAsync();
                await using var cmd = new NpgsqlCommand("""
                    INSERT INTO tasks_jira.connections (id, workspace_id, name, base_url, auth_email, secret, key_version, jql, enabled, created_at, updated_at)
                    VALUES (@id, @ws, 'Jira cũ', @url, @email, @secret, @version, 'project = MIG', false, now(), now())
                    """, conn);
                cmd.Parameters.AddWithValue("id", legacy);
                cmd.Parameters.AddWithValue("ws", p.WorkspaceId);
                cmd.Parameters.AddWithValue("url", jira.BaseUrl);
                cmd.Parameters.AddWithValue("email", jira.Email);
                cmd.Parameters.AddWithValue("secret", box.Seal(jira.Token, legacy));
                cmd.Parameters.AddWithValue("version", box.CurrentVersion);
                await cmd.ExecuteNonQueryAsync();
            }
            var migrator = f.Get<JiraIntegrationsMigrator>();
            var moved = await migrator.RunAsync(CancellationToken.None);
            var again = await migrator.RunAsync(CancellationToken.None);
            global = (await f.As(f.Gina, m => m.Query(new GetProjectJiraQuery(p.Id)).AsTask())).GlobalConnectionId;
            var account = await JiraConnect.TestAsync(f, p.Id);
            return Expect(moved >= 1 && again == 0, $"migrator moved {moved}, then {again}")
                ?? Expect(global is not null, "legacy connection has no global connection")
                ?? Expect(account == "Copilot Bot", $"test after migration: {account}");
        }
        finally
        {
            await DeleteAsync(f, f.Gina, p);
            await IntegrationsCleanup.JiraAsync(f.Connection, [p.WorkspaceId], global is { } g ? [g] : []);
        }
    }

    private static async Task<string?> McpLinked(AgentsFixture f)
    {
        var project = Guid.CreateVersion7();
        Guid? server = null;
        try
        {
            await SqlAsync(f.Connection, """
                UPDATE iam.users SET integrations_admin = true WHERE id = @carol;
                INSERT INTO tasks.projects (id, workspace_id, key, name, created_at, updated_at, created_by) VALUES (@p, @ws, 'MCPL', 'MCP', now(), now(), @carol);
                INSERT INTO tasks.project_members (project_id, user_id, role, added_at) VALUES (@p, @carol, 'admin', now());
                """, f, project);
            var plain = await Throws<ForbiddenException>(() => f.As(f.Dave, m => m.Send(new SaveGlobalMcpServerCommand(null, "gdocs", McpUrl, null)).AsTask()));
            server = await f.As(f.Carol, m => m.Send(new SaveGlobalMcpServerCommand(null, "gdocs", McpUrl, null)).AsTask());
            var before = await f.As(f.Carol, m => m.Query(new ListToolsQuery(f.Workspace)).AsTask());
            var linked = await f.As(f.Carol, m => m.Send(new SetWorkspaceMcpLinksCommand(f.Workspace, [server.Value])).AsTask());
            var foreign = await Throws<NotFoundException>(() => f.As(f.Carol, m => m.Send(new SetWorkspaceMcpLinksCommand(f.Other, [server.Value])).AsTask()));
            var mine = await f.As(f.Carol, m => m.Query(new ListToolsQuery(f.Workspace)).AsTask());
            var other = await f.As(f.Dave, m => m.Query(new ListToolsQuery(f.Other)).AsTask());
            return Expect(plain?.Reason == "TASKS_INTEGRATIONS_ADMIN", $"plain user saved a global MCP server: {plain?.Reason ?? "allowed"}")
                ?? Expect(before.All(t => !t.Name.StartsWith("gdocs__", StringComparison.Ordinal)), "global server visible before the link")
                ?? Expect(linked is [var l] && l == server, $"links: {string.Join(",", linked)}")
                ?? Expect(foreign is not null, "linked a workspace that is not a project of the caller")
                ?? Expect(mine.Any(t => t.Name == "gdocs__search"), $"linked workspace tools: {string.Join(",", mine.Select(t => t.Name))}")
                ?? Expect(other.All(t => !t.Name.StartsWith("gdocs__", StringComparison.Ordinal)), "global server leaked to a workspace without the link");
        }
        finally
        {
            if (server is { } id) await f.As(f.Carol, m => m.Send(new DeleteGlobalMcpServerCommand(id)).AsTask());
            await SqlAsync(f.Connection, """
                DELETE FROM tools.workspace_mcp_links WHERE workspace_id = @ws;
                DELETE FROM tasks.project_members WHERE project_id = @p;
                DELETE FROM tasks.projects WHERE id = @p;
                UPDATE iam.users SET integrations_admin = false WHERE id = @carol;
                """, f, project);
        }
    }

    private const string McpUrl = "https://mcp.test/mcp";

    private static SaveGlobalJiraConnectionCommand Global(FakeJira jira) =>
        new(null, "P13W2 " + Guid.CreateVersion7().ToString("N")[^8..], jira.BaseUrl, jira.Email, jira.Token, JiraSecret);

    private static SetProjectJiraCommand Bind(ProjectDetailRow p, Guid global, string key) =>
        new(p.Id, global, key, "project = " + key, FakeJira.StoryPoints, "Task", "", "UTC", false);

    private static byte[] Body(string issueId, string projectKey) => Encoding.UTF8.GetBytes(new JsonObject
    {
        ["timestamp"] = 1, ["webhookEvent"] = "jira:issue_updated",
        ["issue"] = new JsonObject { ["id"] = issueId, ["key"] = projectKey + "-1", ["fields"] = new JsonObject { ["project"] = new JsonObject { ["key"] = projectKey } } },
    }.ToJsonString());

    private static Task<ProjectDetailRow> CreateAsync(RunsFixture f, string prefix) =>
        f.As(f.Gina, m => m.Send(new CreateTaskProjectCommand(prefix + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant(), "Kết nối toàn cục", "")).AsTask());

    private static async Task DeleteAsync(RunsFixture f, Guid user, params ProjectDetailRow[] projects)
    {
        foreach (var p in projects) await f.As(user, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
    }

    private static async Task<long> CountAsync(RunsFixture f, string sql, params Guid[] workspaces)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("ws", workspaces);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    private static async Task SqlAsync(string connection, string sql, AgentsFixture f, Guid project)
    {
        await using var conn = new NpgsqlConnection(connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("carol", f.Carol);
        cmd.Parameters.AddWithValue("ws", f.Workspace);
        cmd.Parameters.AddWithValue("p", project);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
