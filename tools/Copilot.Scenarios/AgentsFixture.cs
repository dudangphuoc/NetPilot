using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Harness.Testing;
using Copilot.Modules.Agents;
using Copilot.Modules.Identity;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tools;
using Copilot.Modules.Tools.Mcp;
using Copilot.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Copilot.Scenarios;

/// <summary>Identity + Agents + Tools over the scratch database, MCP through the stub handler, and an AgentLoop wired
/// to the database catalog. Seeds workspace "agents-ws" (carol builder, dave viewer) and "agents-other".</summary>
public sealed class AgentsFixture : IAsyncDisposable
{
    private readonly ServiceProvider _services;
    private readonly ScratchDatabase _db;

    public AgentsFixture(ScratchDatabase db)
    {
        _db = db;
        var config = new ConfigurationBuilder().AddInMemoryCollection([
            new("Security:TokenPepper", "scenario-pepper-0123456789-0123456789"),
            new("Security:SecretKeys", "1:" + Convert.ToBase64String("scenario-secretbox-key-32-bytes!"u8.ToArray())),
        ]).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton(new McpHttp(Stub));
        services.AddSingleton(new AgentDefinition("hello", 1, "built-in", "Bạn là {{agent}}.", new JsonObject(), ["get_*"], false, new AgentLimits()));
        services.AddSingleton<IPolicyVersions>(new PolicyVersionsStub(3));
        services.AddCopilotData(db.Connection);
        IdentityModule.Register(services, config);
        ToolsModule.Register(services, config);
        AgentsModule.Register(services, config);
        _services = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    public StubProviders Stub { get; } = new();
    public Guid Carol { get; } = Guid.CreateVersion7();
    public Guid Dave { get; } = Guid.CreateVersion7();
    public Guid Ada { get; } = Guid.CreateVersion7();
    public Guid Workspace { get; } = Guid.CreateVersion7();
    public Guid Other { get; } = Guid.CreateVersion7();
    public InMemoryRunStore Store { get; } = new();

    public string Connection => _db.Connection;

    public IAgentCatalog Catalog => _services.GetRequiredService<IAgentCatalog>();

    public AgentLoop Loop(ScriptedChatClient model) => new(model, Catalog, _services.GetRequiredService<ToolCatalog>(), [new SideEffectApproval()], [], Store,
        _services.GetRequiredService<ITemplateRenderer>(), _services.GetRequiredService<IClock>(), _services.GetRequiredService<IRunEnvironments>());

    public async Task SeedAsync()
    {
        await using var conn = new NpgsqlConnection(_db.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO iam.users (id, email, name, is_instance_admin, created_at) VALUES
              (@carol, 'carol@copilot.local', 'Carol', false, now()), (@dave, 'dave@copilot.local', 'Dave', false, now()),
              (@ada, 'ada@copilot.local', 'Ada', false, now());
            INSERT INTO iam.workspaces (id, slug, name, created_at) VALUES (@ws, 'agents-ws', 'Agents', now()), (@other, 'agents-other', 'Other', now());
            INSERT INTO iam.members (workspace_id, user_id, role, created_at) VALUES (@ws, @carol, 'developer', now()), (@ws, @dave, 'member', now()), (@ws, @ada, 'admin', now()), (@other, @dave, 'admin', now());
            """, conn);
        foreach (var (name, id) in new[] { ("carol", Carol), ("dave", Dave), ("ada", Ada), ("ws", Workspace), ("other", Other) }) cmd.Parameters.AddWithValue(name, id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<T> As<T>(Guid user, Func<IMediator, Task<T>> body)
    {
        await using var scope = _services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<CurrentUser>().SignIn(user, false, null);
        return await body(scope.ServiceProvider.GetRequiredService<IMediator>());
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();
}
