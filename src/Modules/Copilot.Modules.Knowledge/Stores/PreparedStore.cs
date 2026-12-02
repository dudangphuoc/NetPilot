namespace Copilot.Modules.Knowledge.Stores;

public sealed record PreparedStore(IVectorStoreFactory Factory, VectorStoreSettings Settings, string Fingerprint);
