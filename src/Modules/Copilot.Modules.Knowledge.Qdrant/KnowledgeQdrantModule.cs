using Copilot.Harness;
using Copilot.Modules.Knowledge.Stores;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: HarnessModule(typeof(Copilot.Modules.Knowledge.Qdrant.KnowledgeQdrantModule), "knowledge-qdrant", ModuleLayer.Foundation)]

namespace Copilot.Modules.Knowledge.Qdrant;

public sealed class KnowledgeQdrantModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration) =>
        services.AddSingleton<IVectorStoreFactory, QdrantVectorStoreFactory>();
}
