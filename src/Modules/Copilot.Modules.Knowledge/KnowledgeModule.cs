using Copilot.Harness;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Connectors.Git;
using Copilot.Modules.Knowledge.Connectors.S3;
using Copilot.Modules.Knowledge.Connectors.Web;
using Copilot.Modules.Knowledge.Context;
using Copilot.Modules.Knowledge.Context.Run;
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
        services.AddSingleton<IConnectorSource, S3ConnectorSource>();
        services.AddSingleton<IConnectorSource, GitConnectorSource>();
        services.AddSingleton<IConnectorSource, WebConnectorSource>();
        RegisterContext(services, configuration);
        services.AddSingleton(new ConnectorHostGuard(bool.TryParse(configuration["Knowledge:AllowPrivateConnectorHosts"], out var allowConnector) && allowConnector));
        services.AddSingleton(ConnectorSettings(configuration));
        services.AddSingleton<ConnectorDrafts>();
        services.AddSingleton<ConnectorDocuments>();
        services.AddSingleton<ConnectorRunner>();
        services.AddSingleton<ConnectorPurger>();
        services.AddHostedService<ConnectorWorker>();
        services.AddSingleton(KnowledgeTools.Plugin);
        services.AddSingleton<AITool>(sp => KnowledgeTools.Search(sp.GetRequiredService<KnowledgeSearch>()));
        services.AddGeneratedHandlers();
    }

    private static void RegisterContext(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<ContextSettingsCache>();
        services.AddSingleton<ContextItems>();
        services.AddSingleton<ContextEmbedder>();
        services.AddSingleton(new ContextWorkerOptions(int.TryParse(configuration["Knowledge:ContextWorkers"], out var workers) && workers > 0 ? workers : 1));
        services.AddHostedService<ContextEmbedWorker>();
        services.AddSingleton(ContextTools.Plugin);
        services.AddSingleton<AITool>(sp => ContextTools.List(sp.GetRequiredService<IContextReader>()));
        services.AddSingleton<AITool>(sp => ContextTools.Get(sp.GetRequiredService<IContextReader>()));
        services.AddSingleton<AITool>(sp => ContextTools.Search(sp.GetRequiredService<IContextReader>()));
        services.AddSingleton<IContextReader, ContextReader>();
        services.AddSingleton<IContextWriter, ContextWriter>();
        services.AddSingleton<IRunContextSource, ContextRunSource>();
    }

    private static ConnectorOptions ConnectorSettings(IConfiguration configuration)
    {
        int Int(string key, int fallback) => int.TryParse(configuration["Knowledge:" + key], out var v) && v > 0 ? v : fallback;
        const long Mb = 1024 * 1024;
        var limits = new ConnectorLimits(Int("ConnectorMaxListed", 50_000), Copilot.Modules.Files.Storage.FileStore.MaxBytes, Int("ConnectorMaxArchiveMb", 100) * Mb,
            Int("ConnectorMaxExpandedMb", 1024) * Mb, Int("ConnectorMaxArchiveEntries", 20_000), Int("ConnectorMaxPages", 500));
        return new ConnectorOptions(Int("ConnectorWorkers", 2), Int("ConnectorWorkspaceConcurrency", 1), Int("ConnectorMaxDocuments", 1000),
            Int("ConnectorMinIntervalMinutes", 5), TimeSpan.FromMinutes(Int("ConnectorRunTimeoutMinutes", 30)), limits);
    }
}
