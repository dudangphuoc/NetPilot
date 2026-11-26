using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Providers.Connections;
using Copilot.Modules.Providers.Connectors;
using Copilot.Modules.Providers.Persistence;
using Microsoft.Extensions.AI;
using Npgsql;

namespace Copilot.Scenarios;

public static partial class ProviderScenarios
{
    /// <summary>C-36: device flow (pending, approved), tokens sealed, plan models offered, chat via the sidecar
    /// with a refreshed token; no API-key path, never workspace-owned.</summary>
    private static async Task<string?> ConnectorDeviceFlow(ProvidersFixture f)
    {
        var carol = await f.AddUserAsync("connector-user@copilot.local");
        var started = await f.As(carol, m => m.Send(new StartGitHubLoginCommand()).AsTask());
        var first = await f.As(carol, m => m.Send(new PollGitHubLoginCommand(started.LoginId)).AsTask());
        var second = await f.As(carol, m => m.Send(new PollGitHubLoginCommand(started.LoginId)).AsTask());
        var cards = await f.As(carol, m => m.Query(new ListConnectorsQuery()).AsTask());
        var models = await f.As(carol, m => m.Query(new ListMyModelsQuery(null)).AsTask());
        var answer = await f.Chat.GetResponseAsync([new ChatMessage(ChatRole.System, "Bạn là trợ lý."), new ChatMessage(ChatRole.User, "xin chào")],
            new ProviderScope(null, carol, Model: "gpt-5-mini").ApplyTo(new ChatOptions()));
        var sent = f.Connector.Requests.LastOrDefault();
        return Expect(started.UserCode == "ABCD-1234", $"user code {started.UserCode}")
            ?? Expect(first.Status == LoginStatus.Pending && second.Status == LoginStatus.Connected && second.Account == "@carol-gh", $"polls {first.Status} {second.Status} {second.Account}")
            ?? Expect(cards is [{ Kind: "github_copilot", Available: true, Account: "@carol-gh" }] && cards[0].ConnectionId == second.ConnectionId, "connector card")
            ?? Expect(models.Any(m => m.Model == "gpt-5-mini" && m.OwnerKind == OwnerKind.User), "plan models not offered")
            ?? Expect(answer.Text == "copilot:ghu_refreshed", $"answer '{answer.Text}' (expired token not refreshed?)")
            ?? Expect(sent is { Model: "gpt-5-mini", System: "Bạn là trợ lý." } && sent.Turns.Count == 1, "request to the sidecar")
            ?? await ConnectorAtRestAsync(f, second.ConnectionId!.Value);
    }

    private static async Task<string?> ConnectorAtRestAsync(ProvidersFixture f, Guid connection)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT position('ghu_'::bytea in secret) FROM llm.connections WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("id", connection);
        var plain = (int)(await cmd.ExecuteScalarAsync())!;
        var shared = await Throws<PostgresException>(async () =>
        {
            await using var bad = new NpgsqlCommand("UPDATE llm.connections SET owner_kind = 'workspace', user_id = NULL, workspace_id = @ws WHERE id = @id", conn);
            bad.Parameters.AddWithValue("ws", f.Workspace);
            bad.Parameters.AddWithValue("id", connection);
            await bad.ExecuteNonQueryAsync();
        });
        var byKey = await Throws<ValidationException>(() => f.As(f.Alice, m => m.Send(new CreateConnectionCommand(OwnerKind.User, null, "gh", ProviderProtocol.Chat,
            ProviderType.GithubCopilot, GitHubOptions.Endpoint, "ghu_pasted", "gpt-5-mini")).AsTask()));
        return Expect(plain == 0, "token readable in the sealed secret")
            ?? Expect(shared?.ConstraintName == "connections_connector_user_only", $"workspace-owned connector: {shared?.ConstraintName}")
            ?? Expect(byKey is not null, "a connector was created from a pasted key");
    }
}
