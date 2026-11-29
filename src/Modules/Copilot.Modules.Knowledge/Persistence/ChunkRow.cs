namespace Copilot.Modules.Knowledge.Persistence;

public sealed record ChunkRow(Guid Id, int Ordinal, string Text, string Embedding);
