namespace Copilot.Modules.Knowledge.Persistence;

public sealed record ContextRunMcpRow(Guid Id, string Uri, string Layer, string McpServer, string Path, string Kind, string Title, string Summary,
    string Content, bool Whole, long ServerTotal);
