namespace Copilot.Modules.Knowledge.Stores;

public sealed class BuiltinVectorStoreFactory(BuiltinVectorStore store) : IVectorStoreFactory
{
    public string Kind => StoreKinds.Builtin;

    public IVectorStore Create(VectorStoreSettings settings) => store;
}
