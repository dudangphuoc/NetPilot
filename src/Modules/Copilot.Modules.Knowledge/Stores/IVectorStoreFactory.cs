namespace Copilot.Modules.Knowledge.Stores;

public interface IVectorStoreFactory
{
    string Kind { get; }

    IVectorStore Create(VectorStoreSettings settings);
}
