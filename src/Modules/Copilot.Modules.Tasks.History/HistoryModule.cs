using Copilot.Harness;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Generated;
using Copilot.Modules.Tasks.History.KnowledgeFeed;
using Copilot.Modules.Tasks.History.Plugin;
using Copilot.Modules.Tasks.History.Releases;
using Copilot.Modules.Tasks.History.Timeline;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: HarnessModule(typeof(Copilot.Modules.Tasks.History.HistoryModule), "tasks-history", ModuleLayer.Products)]

namespace Copilot.Modules.Tasks.History;

public sealed class HistoryModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<ITaskTimelineSink, HistorySink>();
        services.AddSingleton<TimelineKnowledgeSteps>();
        services.AddHostedService<TimelineKnowledgeWorker>();
        services.AddSingleton<ProjectKnowledgeSteps>();
        services.AddHostedService<ProjectKnowledgeFeed>();
        services.AddScoped<ReleaseCollector>();
        services.AddScoped<ITaskReleaseSource, HistoryReleaseSource>();
        services.AddScoped<ReleaseDrafts>();
        services.AddSingleton<Copilot.Modules.Tasks.Bot.IBotJobStep, BotReleaseDraftStep>();
        services.AddScoped<ReleaseDocuments>();
        services.AddSingleton(sp => ActivatorUtilities.CreateInstance<ReleaseComposer>(sp, configuration["Tasks:ReleaseDraftSuffix"] ?? "/no_think"));
        services.AddSingleton(HistoryTools.Plugin);
        services.AddSingleton<AITool>(sp => HistoryTools.Search(sp.GetRequiredService<IServiceScopeFactory>()));
        services.AddSingleton<AITool>(sp => HistoryTools.Get(sp.GetRequiredService<IServiceScopeFactory>()));
        services.AddSingleton<AITool>(sp => HistoryTools.NoteAdd(sp.GetRequiredService<IServiceScopeFactory>()));
        services.AddSingleton<AITool>(sp => HistoryTools.ReleaseDraft(sp.GetRequiredService<IServiceScopeFactory>()));
        services.AddGeneratedHandlers();
    }
}
