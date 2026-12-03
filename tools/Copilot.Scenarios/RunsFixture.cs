using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Harness.Testing;
using Copilot.Modules.Governance;
using Copilot.Modules.Identity;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Runs;
using Copilot.Modules.Runs.Recording;
using Copilot.Maf.Sdk;
using Microsoft.Agents.AI;
using Copilot.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Copilot.Scenarios;

public sealed class RunsFixture : IAsyncDisposable
{
    private readonly ServiceProvider _services;
    private readonly ScratchDatabase _db;

    public RunsFixture(ScratchDatabase db)
    {
        _db = db;
        var config = new ConfigurationBuilder().AddInMemoryCollection([new("Security:TokenPepper", "scenario-pepper-0123456789-0123456789"), new("Mcp:ApprovalWaitSeconds", "4"), new("Knowledge:AllowPrivateConnectorHosts", "true"), new("Sandbox:Url", Sandbox.BaseUri.ToString()), new("TasksJira:AllowAnyHost", "true"),
                new("Security:SecretKeys", "1:" + Convert.ToBase64String("scenario-secretbox-key-32-bytes!"u8.ToArray()))])
            .AddInMemoryCollection(GitHub.Settings())
            .AddEnvironmentVariables().Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton(new Copilot.Modules.Providers.Runtime.ProviderHttp(ProviderStub));
        Copilot.Modules.Providers.ProvidersModule.Register(services, config);
        services.AddSingleton(Model);
        services.AddSingleton<IChatClient>(Model);
        services.AddSingleton<IAgentCatalog>(new InMemoryAgentCatalog([
            new AgentDefinition("ops", 1, "ops", "Bạn là {{agent}}.", new JsonObject(), ["ticket_*", "weather_*", "slow_*"], false, new AgentLimits(MaxSteps: 6, ToolTimeoutSeconds: 30)),
            new AgentDefinition("client", 1, "client", "Bạn là {{agent}}.", new JsonObject(), [], true, new AgentLimits(MaxSteps: 6)), new AgentDefinition("auto", 1, "auto", "Bạn là {{agent}}.", new JsonObject(), ["task_*", "project_*"], false, new AgentLimits(MaxSteps: 6))]));
        services.AddSingleton(sp => new ToolCatalog([.. SampleTools.All(), .. sp.GetServices<AITool>().Where(t => t.Name.StartsWith("context_", StringComparison.Ordinal) || t.Name.StartsWith("task_", StringComparison.Ordinal) || t.Name.StartsWith("project_", StringComparison.Ordinal))]));
        services.AddSingleton<ITemplateRenderer, TemplateRenderer>();
        services.AddSingleton<AgentLoop>();
        services.AddSingleton<IAgentEngine>(sp => sp.GetRequiredService<AgentLoop>());
        services.AddCopilotData(db.Connection);
        IdentityModule.Register(services, config);
        GovernanceModule.Register(services, config);
        Copilot.Modules.Files.FilesModule.Register(services, config);
        FakeEmbeddings.RegisterKnowledge(services, config);
        RunsModule.Register(services, config);
        RegisterTasks(services, config);
        services.AddCopilotMafAgent("maf-ops", ctx => ctx.ChatClient.AsAIAgent(instructions: "Bạn là trợ lý MAF.", tools: [.. ctx.Tools]), ["ticket_*", "weather_*"]);
        Copilot.Modules.Maf.MafModule.Register(services, config);
        _services = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        var host = new LoopbackHost(() => Get<Copilot.Modules.Maf.Remote.PluginHostCore>());
        Copilot.Maf.Sdk.Runner.RunnerCore? core = null;
        core = new Copilot.Maf.Sdk.Runner.RunnerCore([new("maf-remote", 1, "maf-remote", ["ticket_*", "weather_*"],
            ctx => ctx.ChatClient.AsAIAgent(instructions: "Bạn là trợ lý MAF.", tools: [.. ctx.Tools]))], host, _services);
        Runner = new LoopbackRunner(() => core);
        new Copilot.Modules.Maf.Remote.RunnerAgentLoader(Runner, Get<Copilot.Modules.Maf.Remote.RunnerCallbacks>(), Get<Copilot.Modules.Maf.MafRegistry>(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<Copilot.Modules.Maf.Remote.RunnerAgentLoader>.Instance).LoadAsync(CancellationToken.None).GetAwaiter().GetResult();
    }

    private void RegisterTasks(ServiceCollection services, IConfiguration config)
    {
        Copilot.Modules.Tasks.TasksModule.Register(services, config);
        Copilot.Modules.Tasks.Jira.TasksJiraModule.Register(services, config);
        Copilot.Modules.Tasks.History.HistoryModule.Register(services, config);
        Copilot.Modules.Tasks.Reports.ReportsModule.Register(services, config);
        Copilot.Modules.Tasks.GitHub.TasksGitHubModule.Register(services, config);
        Copilot.Modules.Tasks.Quality.QualityModule.Register(services, config);
        services.AddSingleton(_ => GitHub);
    }

    public FakeHttpServer Sandbox { get; } = new FakeHttpServer { Handler = TasksReportsScenarios.FakeSandbox }.Start();

    public FakeGitHub GitHub { get; } = new FakeGitHub().Start();
    public ModelSlot Model { get; } = new();
    public StubProviders ProviderStub { get; } = new();
    public Guid Gina { get; } = Guid.CreateVersion7();
    public Guid Erin { get; } = Guid.CreateVersion7();
    public Guid Frank { get; } = Guid.CreateVersion7();
    public Guid Workspace { get; } = Guid.CreateVersion7();
    public string Connection => _db.Connection;

    public T Get<T>() where T : notnull => _services.GetRequiredService<T>();

    public Copilot.Modules.Maf.Remote.IMafRunnerClient Runner { get; } = null!;

    public async Task SeedAsync()
    {
        await using var conn = new NpgsqlConnection(_db.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO iam.users (id, email, name, is_instance_admin, created_at) VALUES
              (@gina, 'gina@copilot.local', 'Gina', false, now()), (@erin, 'erin@copilot.local', 'Erin', false, now()), (@frank, 'frank@copilot.local', 'Frank', false, now());
            INSERT INTO iam.workspaces (id, slug, name, created_at) VALUES (@ws, 'runs-ws', 'Runs', now());
            INSERT INTO iam.members (workspace_id, user_id, role, created_at) VALUES (@ws, @gina, 'admin', now()), (@ws, @erin, 'admin', now()), (@ws, @frank, 'member', now());
            """, conn);
        foreach (var (name, id) in new[] { ("gina", Gina), ("erin", Erin), ("frank", Frank), ("ws", Workspace) }) cmd.Parameters.AddWithValue(name, id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<T> As<T>(Guid user, Func<IMediator, Task<T>> body, bool instanceAdmin = false)
    {
        await using var scope = _services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<CurrentUser>().SignIn(user, instanceAdmin, null);
        return await body(scope.ServiceProvider.GetRequiredService<IMediator>());
    }

    public Task<List<RunEvent>> RunAsync(Guid? workspace, Guid user, params ScriptedTurn[] turns) => RunAgentAsync("ops", workspace, user, turns);

    public async Task<List<RunEvent>> RunAgentAsync(string agent, Guid? workspace, Guid user, params ScriptedTurn[] turns)
    {
        Model.Current = new ScriptedChatClient(turns);
        var request = new RunRequest(agent, "thread-" + Guid.CreateVersion7(), [new ChatMessage(ChatRole.User, "xử lý giúp")], [], user.ToString(), workspace?.ToString());
        return await Fixture.Collect(Get<IAgentRunner>().RunAsync(request, default));
    }

    public async Task<T> InScope<T>(Guid user, Func<IServiceProvider, Task<T>> body)
    {
        await using var scope = _services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<Copilot.Modules.Identity.Access.CurrentUser>().SignIn(user, false, null);
        return await body(scope.ServiceProvider);
    }

    public async Task<T> Anonymous<T>(Func<IMediator, Task<T>> body)
    {
        await using var scope = _services.CreateAsyncScope();
        return await body(scope.ServiceProvider.GetRequiredService<IMediator>());
    }

    public Task WaitAsync(string runId) => Get<RunExecutor>().WaitAsync(runId);

    public async Task<(Copilot.Modules.Runs.Threads.ChatStarted Turn, List<RunEvent> Events)> ChatAsync(Guid user, Copilot.Modules.Runs.Threads.StartChatCommand command,
        params ScriptedTurn[] turns)
    {
        Model.Current = new ScriptedChatClient(turns);
        var turn = await As(user, m => m.Send(command).AsTask());
        return (turn, await FollowAsync(turn.RunId, 0));
    }

    public async Task<List<RunEvent>> FollowAsync(string runId, long after)
    {
        var events = new List<RunEvent>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        await foreach (var e in Get<Copilot.Modules.Runs.Live.RunFollower>().FollowAsync(runId, after, timeout.Token)) if (e is not null) events.Add(e);
        return events;
    }

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        await Sandbox.DisposeAsync();
        await GitHub.DisposeAsync();
    }
}
