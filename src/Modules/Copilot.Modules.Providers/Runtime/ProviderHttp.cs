namespace Copilot.Modules.Providers.Runtime;

/// <summary>One shared HTTP handler for every provider call; scenarios swap it for a stub so no network is
/// needed.</summary>
public sealed class ProviderHttp(HttpMessageHandler handler)
{
    public HttpClient Create(TimeSpan timeout) => new(handler, disposeHandler: false) { Timeout = timeout };
}
