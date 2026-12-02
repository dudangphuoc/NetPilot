namespace Copilot.Modules.Knowledge.Stores;

public sealed record ChunkInput(int Ordinal, string Text, string TextHash, string Embedding);
