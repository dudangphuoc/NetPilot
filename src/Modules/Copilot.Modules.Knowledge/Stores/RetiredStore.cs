namespace Copilot.Modules.Knowledge.Stores;

public sealed record RetiredStore(IVectorStore Store, DateTimeOffset At);
