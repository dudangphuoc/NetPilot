namespace Copilot.Modules.Tools.Mcp;

public sealed class McpHttp(HttpMessageHandler handler)
{
    public HttpClient Create() => new(handler, disposeHandler: false) { Timeout = TimeSpan.FromSeconds(60) };
}
