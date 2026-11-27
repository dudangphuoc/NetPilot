using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Identity;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Providers;
using Copilot.Modules.Providers.Runtime;
using Copilot.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Copilot.Scenarios;

/// <summary>Identity + Providers over the scratch database with the stub provider HTTP handler. Seeds an instance
/// admin, a workspace "byok" with alice (builder) and bob (viewer), and a second workspace "strict".</summary>
public sealed class ProvidersFixture : IAsyncDisposable
{
    private readonly ServiceProvider _services;
    private readonly ScratchDatabase _db;

    public ProvidersFixture(ScratchDatabase db)
    {
        _db = db;
        var config = new ConfigurationBuilder().AddInMemoryCollection([
            new("Security:TokenPepper", "scenario-pepper-0123456789-0123456789"),
            new("Security:SecretKeys", "1:" + Convert.ToBase64String("scenario-secretbox-key-32-bytes!"u8.ToArray())),
            new("Connectors:GitHub:ClientId", "Iv1.scenario"), new("Connectors:GitHub:ClientSecret", "scenario-secret"),
            new("Connectors:GitHub:BaseUrl", "https://github.test/"), new("Connectors:GitHub:ApiUrl", "https://api.github.test/"),
            new("Connectors:Copilot:Url", "http://connector.test/"),
        ]).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton(Stub);
        services.AddSingleton(new ProviderHttp(Stub));
        services.AddCopilotData(db.Connection);
        services.AddSingleton<Copilot.Modules.Providers.Connectors.IConnectorClient>(Connector);
        IdentityModule.Register(services, config);
        ProvidersModule.Register(services, config);
        _services = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    public StubProviders Stub { get; } = new();

    public FakeConnector Connector { get; } = new();

    public string Connection => _db.Connection;

    /// <summary>A user with no keys and no workspace (connector scenarios).</summary>
    public async Task<Guid> AddUserAsync(string email)
    {
        var id = Guid.CreateVersion7();
        await using var conn = new NpgsqlConnection(_db.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("INSERT INTO iam.users (id, email, name, is_instance_admin, created_at) VALUES (@id, @email, @email, false, now())", conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("email", email);
        await cmd.ExecuteNonQueryAsync();
        return id;
    }

    public Guid Admin { get; } = Guid.CreateVersion7();
    public Guid Alice { get; } = Guid.CreateVersion7();
    public Guid Bob { get; } = Guid.CreateVersion7();
    public Guid Workspace { get; } = Guid.CreateVersion7();
    public Guid Strict { get; } = Guid.CreateVersion7();

    public IChatClient Chat => _services.GetRequiredService<IChatClient>();

    public IDecisionService Decisions => _services.GetRequiredService<IDecisionService>();

    public T Get<T>() where T : notnull => _services.GetRequiredService<T>();

    public async Task SeedAsync()
    {
        await using var conn = new NpgsqlConnection(_db.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO iam.users (id, email, name, is_instance_admin, created_at) VALUES
              (@admin, 'padmin@copilot.local', 'Admin', true, now()), (@alice, 'alice@copilot.local', 'Alice', false, now()),
              (@bob, 'bob@copilot.local', 'Bob', false, now());
            INSERT INTO iam.workspaces (id, slug, name, created_at) VALUES (@ws, 'byok', 'BYOK', now()), (@strict, 'strict', 'Strict', now());
            INSERT INTO iam.members (workspace_id, user_id, role, created_at) VALUES
              (@ws, @alice, 'developer', now()), (@ws, @bob, 'member', now()), (@strict, @bob, 'member', now()), (@ws, @admin, 'owner', now());
            """, conn);
        foreach (var (name, id) in new[] { ("admin", Admin), ("alice", Alice), ("bob", Bob), ("ws", Workspace), ("strict", Strict) }) cmd.Parameters.AddWithValue(name, id);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Runs a request as a user (UnitOfWork commits commands).</summary>
    public async Task<T> As<T>(Guid user, Func<IMediator, Task<T>> body)
    {
        await using var scope = _services.CreateAsyncScope();
        var current = scope.ServiceProvider.GetRequiredService<CurrentUser>();
        current.SignIn(user, user == Admin, null);
        return await body(scope.ServiceProvider.GetRequiredService<IMediator>());
    }

    public async Task<string> AskAsync(Guid? workspace, Guid? user) => (await AskFullAsync(workspace, user)).Text;

    public Task<ChatResponse> AskFullAsync(Guid? workspace, Guid? user) =>
        Chat.GetResponseAsync([new ChatMessage(ChatRole.User, "xin chào")], new ProviderScope(workspace, user).ApplyTo(new ChatOptions()));

    public ValueTask DisposeAsync() => _services.DisposeAsync();
}
