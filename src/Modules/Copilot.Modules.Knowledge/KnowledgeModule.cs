using Copilot.Harness;
using Copilot.Modules.Knowledge.Generated;
using Copilot.Modules.Knowledge.Graph;
using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Knowledge.Plugin;
using Copilot.Modules.Knowledge.Stores;
using Copilot.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

[assembly: HarnessModule(typeof(Copilot.Modules.Knowledge.KnowledgeModule), "knowledge", ModuleLayer.Foundation)]

namespace Copilot.Modules.Knowledge;

public sealed class KnowledgeModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(_ => new EmbeddingClient(new HttpClient { Timeout = TimeSpan.FromMinutes(2) },
            configuration["Knowledge:EmbeddingEndpoint"] ?? configuration["Providers:Default:Endpoint"] ?? "http://localhost:11434/v1",
            configuration["Knowledge:EmbeddingModel"] ?? "bge-m3"));
        services.TryAddSingleton(_ => SecretBox.Parse(configuration["Security:SecretKeys"]));
        services.AddSingleton(new StoreHostGuard(bool.TryParse(configuration["Knowledge:AllowPrivateStoreHosts"], out var allowPrivate) && allowPrivate));
        services.AddSingleton<BuiltinVectorStore>();
        services.AddSingleton<IVectorStoreFactory, BuiltinVectorStoreFactory>();
        services.AddSingleton<IVectorStoreFactory, PgVectorStoreFactory>();
        services.AddSingleton<VectorStoreRegistry>();
        services.AddSingleton<IVectorIndex, VectorIndex>();
        services.AddSingleton<ChunkPackStore>();
        services.AddSingleton<KnowledgeQuotas>();
        services.AddSingleton<StoreMover>();
        services.AddHostedService<StoreMoveWorker>();
        services.AddSingleton<IGraphIndex, PgGraphIndex>();
        services.AddSingleton(sp => ActivatorUtilities.CreateInstance<GraphExtractor>(sp, configuration["Knowledge:ExtractionSuffix"] ?? "/no_think"));
        services.AddSingleton<KnowledgeStore>();
        services.AddSingleton<KnowledgeSearch>();
        var maxCalls = int.TryParse(configuration["Knowledge:GraphMaxCalls"], out var n) ? n : 6;
        services.AddSingleton(sp => ActivatorUtilities.CreateInstance<SourceProcessor>(sp, maxCalls));
        services.AddSingleton(new KnowledgeWorkerOptions(int.TryParse(configuration["Knowledge:Workers"], out var w) ? w : 2,
            int.TryParse(configuration["Knowledge:WorkspaceConcurrency"], out var c) ? c : 1));
        services.AddHostedService<KnowledgeWorker>();
        services.AddSingleton(KnowledgeTools.Plugin);
        services.AddSingleton<AITool>(sp => KnowledgeTools.Search(sp.GetRequiredService<KnowledgeSearch>()));
        services.AddGeneratedHandlers();
    }
}
