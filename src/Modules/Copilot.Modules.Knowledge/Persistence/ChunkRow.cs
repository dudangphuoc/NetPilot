namespace Copilot.Modules.Knowledge.Persistence;

/// <summary>A chunk of a source; Embedding is pgvector text "[0.1,…]".</summary>
public sealed record ChunkRow(Guid Id, int Ordinal, string Text, string Embedding);
