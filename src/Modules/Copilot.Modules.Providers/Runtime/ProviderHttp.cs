namespace Copilot.Modules.Providers.Runtime;

public sealed class ProviderHttp(HttpMessageHandler handler)
{
    public HttpClient Create(TimeSpan timeout) => new(handler, disposeHandler: false) { Timeout = timeout };
}
