using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Tools.Persistence;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Tools.Mcp;

/// <summary>Tools of the run's workspace MCP servers (none outside a workspace).</summary>
public sealed class McpToolSource(IServiceScopeFactory scopes, McpConnections connections) : IToolSource
{
    public async ValueTask<IReadOnlyList<AIFunction>> GetAsync(ProviderScope scope, CancellationToken ct)
    {
        if (scope.WorkspaceId is not { } ws) return [];
        List<McpServerSecretRow> servers;
        await using (var services = scopes.CreateAsyncScope())
            servers = await services.ServiceProvider.GetRequiredService<IReadSession>().McpServerSecretsAsync(ws, ct);
        var all = new List<AIFunction>();
        foreach (var server in servers) all.AddRange(await connections.ToolsAsync(server, ct));
        return all;
    }
}
