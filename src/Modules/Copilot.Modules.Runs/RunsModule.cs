using Copilot.Harness;
using Copilot.Modules.Runs.Commands;
using Copilot.Modules.Runs.Generated;
using Copilot.Modules.Runs.Recording;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: HarnessModule(typeof(Copilot.Modules.Runs.RunsModule), "runs", ModuleLayer.Core)]

namespace Copilot.Modules.Runs;

/// <summary>Module runs (H07): runs, events and approvals in Postgres; the recording IAgentRunner; background resume,
/// cancel and the interrupted-run sweep.</summary>
public sealed class RunsModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IRunStore, PostgresRunStore>();
        services.AddSingleton(Mcp.McpOptions.From(configuration));
        services.AddSingleton<Status.PublicStatusCache>();
        services.AddScoped<Mcp.McpSessions>();
        services.AddSingleton<IRunMiddleware>(sp => sp.GetService<IRunEnvironments>() is { } envs
            ? new BudgetRunMiddleware(sp.GetRequiredService<IServiceScopeFactory>(), envs, sp.GetRequiredService<Copilot.Security.IClock>())
            : new NoBudget());
        services.AddSingleton<Live.RunEventHub>();
        services.AddSingleton<Live.RunFollower>();
        services.AddHostedService<Live.RunNotifications>();
        services.AddSingleton(new Threads.ContextWindows(configuration));
        if (string.Equals(configuration["Chat:ModelTitles"], "true", StringComparison.OrdinalIgnoreCase))
            services.AddSingleton(sp => ActivatorUtilities.CreateInstance<Threads.ThreadTitler>(sp, configuration["Chat:CompactionSuffix"] ?? "/no_think"));
        services.AddSingleton(sp => new Threads.ThreadWriter(sp.GetRequiredService<IServiceScopeFactory>(), sp.GetRequiredService<Copilot.Security.IClock>(),
            sp.GetRequiredService<Threads.ContextWindows>(), sp.GetService<Threads.ThreadTitler>()));
        services.AddSingleton(sp => ActivatorUtilities.CreateInstance<Threads.ThreadSummarizer>(sp, configuration["Chat:CompactionSuffix"] ?? "/no_think"));
        services.AddSingleton<Threads.CompactionWorker>();
        services.AddHostedService(sp => sp.GetRequiredService<Threads.CompactionWorker>());
        services.AddSingleton<IAgentRunner>(sp => ActivatorUtilities.CreateInstance<RecordingAgentRunner>(sp));
        services.AddSingleton<RunExecutor>();
        var maxConcurrent = int.TryParse(configuration["Runs:MaxConcurrent"], out var n) ? n : 4;
        services.AddSingleton(sp => ActivatorUtilities.CreateInstance<Queue.RunQueueWorker>(sp, maxConcurrent));
        services.AddScoped<Queue.RunQueue>();
        services.AddHostedService<Queue.RunQueuePoller>();
        services.AddSingleton<Recording.EventCompactionWorker>();
        services.AddHostedService(sp => sp.GetRequiredService<Recording.EventCompactionWorker>());
        services.AddSingleton<RunsMaintenance>();
        services.AddScoped<RunAccess>();
        services.AddScoped<Threads.ThreadAccess>();
        services.AddGeneratedHandlers();
    }
}
