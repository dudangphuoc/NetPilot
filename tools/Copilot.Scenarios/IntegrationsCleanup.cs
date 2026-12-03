using Npgsql;

namespace Copilot.Scenarios;

public static class IntegrationsCleanup
{
    public static Task JiraAsync(string connection, Guid[] workspaces, Guid[] globals) => RunAsync(connection, """
        DELETE FROM tasks_jira.inbox WHERE workspace_id = ANY(@ws);
        DELETE FROM tasks_jira.outbox WHERE workspace_id = ANY(@ws);
        DELETE FROM tasks_jira.links WHERE workspace_id = ANY(@ws);
        DELETE FROM tasks_jira.sync_runs WHERE workspace_id = ANY(@ws);
        DELETE FROM tasks_jira.project_links WHERE workspace_id = ANY(@ws);
        DELETE FROM tasks_jira.connections WHERE workspace_id = ANY(@ws);
        DELETE FROM tasks_jira.global_connections g
        WHERE g.id = ANY(@g) AND NOT EXISTS (SELECT 1 FROM tasks_jira.connections c WHERE c.global_connection_id = g.id);
        """, workspaces, globals);

    public static Task GitHubAsync(string connection, Guid[] workspaces, Guid[] globals) => RunAsync(connection, """
        DELETE FROM tasks_github.sync_runs WHERE workspace_id = ANY(@ws);
        DELETE FROM tasks_github.item_prs WHERE workspace_id = ANY(@ws);
        DELETE FROM tasks_github.reviews WHERE workspace_id = ANY(@ws);
        DELETE FROM tasks_github.merges WHERE workspace_id = ANY(@ws);
        DELETE FROM tasks_github.pull_requests WHERE workspace_id = ANY(@ws);
        DELETE FROM tasks_github.repos WHERE workspace_id = ANY(@ws);
        DELETE FROM tasks_github.project_bindings WHERE workspace_id = ANY(@ws) OR global_connection_id = ANY(@g);
        DELETE FROM tasks_github.user_connection_tokens WHERE global_connection_id = ANY(@g);
        UPDATE tasks_github.installations SET global_connection_id = NULL WHERE global_connection_id = ANY(@g);
        UPDATE tasks_github.deliveries SET global_connection_id = NULL WHERE global_connection_id = ANY(@g);
        DELETE FROM tasks_github.global_connections WHERE id = ANY(@g);
        """, workspaces, globals);

    public static Task FlagAsync(string connection, Guid user, bool on) => RunAsync(connection,
        "UPDATE iam.users SET integrations_admin = @on WHERE id = @user", [user], [], on);

    private static async Task RunAsync(string connection, string sql, Guid[] workspaces, Guid[] globals, bool on = false)
    {
        await using var conn = new NpgsqlConnection(connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("ws", workspaces);
        cmd.Parameters.AddWithValue("g", globals);
        cmd.Parameters.AddWithValue("user", workspaces.FirstOrDefault());
        cmd.Parameters.AddWithValue("on", on);
        await cmd.ExecuteNonQueryAsync();
    }
}
