namespace Copilot.Modules.Knowledge.Persistence;

/// <summary>A chunk found by vector search, with its cosine similarity.</summary>
public sealed record HitRow(Guid Id, Guid SourceId, string SourceName, int Ordinal, string Text, double Score);
