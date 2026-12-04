using Copilot.Harness;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Quality.Generated;
using Copilot.Modules.Tasks.Quality.Metrics;
using Copilot.Modules.Tasks.Quality.Portfolio;
using Copilot.Modules.Tasks.Quality.Snapshots;
using Copilot.Modules.Tasks.Quality.Sync;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: HarnessModule(typeof(Copilot.Modules.Tasks.Quality.QualityModule), "tasks-quality", ModuleLayer.Products)]

namespace Copilot.Modules.Tasks.Quality;

public sealed class QualityModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<DoneTaskFacts>();
        services.AddScoped<QualityReader>();
        services.AddScoped<PortfolioPerformanceReader>();
        services.AddScoped<ITaskMetricProvider, DoneCountMetric>();
        services.AddScoped<ITaskMetricProvider, CycleTimeMedianMetric>();
        services.AddScoped<ITaskMetricProvider, OnTimeRateMetric>();
        services.AddScoped<ITaskMetricProvider, ReopenRateMetric>();
        services.AddScoped<ITaskMetricProvider, ChangesRequestedRoundsMetric>();
        services.AddSingleton<QualityWorkerSteps>();
        services.AddHostedService<QualityWorker>();
        services.AddGeneratedHandlers();
    }
}
