namespace Copilot.Modules.Knowledge.Persistence;

public sealed record ContextRunItemRow(Guid Id, string Uri, string Layer, string Path, string Kind, string Title, string Summary, long LayerTotal);
