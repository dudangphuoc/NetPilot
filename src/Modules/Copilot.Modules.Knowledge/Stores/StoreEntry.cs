namespace Copilot.Modules.Knowledge.Stores;

public sealed record StoreEntry(IVectorStore Store, string Fingerprint, DateTimeOffset CheckedAt);
