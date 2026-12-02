namespace Copilot.Modules.Knowledge.Context;

public sealed record ContextEntry(Guid Id, string Uri, string Layer, string Pack, string Path, string Kind, string Title, string Summary, int Version, bool Stale);
