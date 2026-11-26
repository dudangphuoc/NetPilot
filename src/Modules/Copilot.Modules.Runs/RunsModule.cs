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
        services.AddSingleton<Live.RunEventHub>();
        services.AddSingleton<Live.RunFollower>();
        services.AddSingleton(new Threads.ContextWindows(configuration));
        services.AddSingleton<Threads.ThreadWriter>();
        services.AddSingleton(sp => ActivatorUtilities.CreateInstance<Threads.ThreadSummarizer>(sp, configuration["Chat:CompactionSuffix"] ?? "/no_think"));
        services.AddSingleton<Threads.CompactionWorker>();
        services.AddHostedService(sp => sp.GetRequiredService<Threads.CompactionWorker>());
        services.AddSingleton<IAgentRunner>(sp => ActivatorUtilities.CreateInstance<RecordingAgentRunner>(sp));
        services.AddSingleton<RunExecutor>();
        var maxConcurrent = int.TryParse(configuration["Runs:MaxConcurrent"], out var n) ? n : 4;
        services.AddSingleton(sp => ActivatorUtilities.CreateInstance<Queue.RunQueueWorker>(sp, maxConcurrent));
        services.AddScoped<Queue.RunQueue>();
        services.AddHostedService<Queue.RunQueuePoller>();
        services.AddSingleton<RunsMaintenance>();
        services.AddScoped<RunAccess>();
        services.AddScoped<Threads.ThreadAccess>();
        services.AddGeneratedHandlers();
    }
}
