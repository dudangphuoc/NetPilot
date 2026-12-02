using Copilot.Modules.Knowledge.Stores;

namespace Copilot.Modules.Knowledge.Qdrant;

public sealed class QdrantVectorStoreFactory : IVectorStoreFactory
{
    public string Kind => "qdrant";

    public IVectorStore Create(VectorStoreSettings settings) => new QdrantVectorStore(settings);
}
