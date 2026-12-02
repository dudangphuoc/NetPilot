namespace Copilot.Modules.Knowledge.Persistence;

public sealed record ContextChunkHitRow(Guid Id, string Layer, string Pack, string Path, string Kind, string Title, string Summary, int Version, bool Stale,
    string Text, double Score);
