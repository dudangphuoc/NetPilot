namespace Copilot.Modules.Tools.Mcp;

/// <summary>The HTTP handler for MCP servers; scenarios swap it for a stub.</summary>
public sealed class McpHttp(HttpMessageHandler handler)
{
    public HttpClient Create() => new(handler, disposeHandler: false) { Timeout = TimeSpan.FromSeconds(60) };
}
