namespace Copilot.Modules.Knowledge.Stores;

public sealed record VectorHit(Guid ChunkId, Guid SourceId, int Ordinal, string Text, double Score);
