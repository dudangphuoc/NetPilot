namespace Copilot.Modules.Knowledge.Stores;

public sealed record VectorChunk(Guid Id, int Ordinal, string Text, string TextHash, float[] Embedding);
