using Copilot.Harness;
using Copilot.Modules.Knowledge.Generated;
using Copilot.Modules.Knowledge.Graph;
using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Knowledge.Plugin;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: HarnessModule(typeof(Copilot.Modules.Knowledge.KnowledgeModule), "knowledge", ModuleLayer.Foundation)]

namespace Copilot.Modules.Knowledge;

/// <summary>Module knowledge (C-31): documents → chunks with bge-m3 embeddings (pgvector) + entity graph (Apache AGE),
/// processed in the background; plugin "knowledge" for the expert.</summary>
public sealed class KnowledgeModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(_ => new EmbeddingClient(new HttpClient { Timeout = TimeSpan.FromMinutes(2) },
            configuration["Knowledge:EmbeddingEndpoint"] ?? configuration["Providers:Default:Endpoint"] ?? "http://172.31.90.20:11434/v1",
            configuration["Knowledge:EmbeddingModel"] ?? "bge-m3"));
        services.AddSingleton<GraphStore>();
        services.AddSingleton(sp => ActivatorUtilities.CreateInstance<GraphExtractor>(sp, configuration["Knowledge:ExtractionSuffix"] ?? "/no_think"));
        services.AddSingleton<KnowledgeStore>();
        services.AddSingleton<KnowledgeSearch>();
        var maxCalls = int.TryParse(configuration["Knowledge:GraphMaxCalls"], out var n) ? n : 6;
        services.AddSingleton(sp => ActivatorUtilities.CreateInstance<SourceProcessor>(sp, maxCalls));
        services.AddHostedService<KnowledgeWorker>();
        services.AddSingleton(KnowledgeTools.Plugin);
        services.AddSingleton<AITool>(sp => KnowledgeTools.Search(sp.GetRequiredService<KnowledgeSearch>()));
        services.AddGeneratedHandlers();
    }
}
