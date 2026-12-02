using System.Net;
using Copilot.Cqrs;
using Copilot.Modules.Knowledge.Stores;

namespace Copilot.Modules.Knowledge.Connectors;

public static class ConnectorHttp
{
    public const string UserAgent = "Copilot-Knowledge/1.0";

    public static HttpClient Create(StoreHostGuard? guard)
    {
        var handler = guard is null || guard.AllowPrivate ? new SocketsHttpHandler { UseProxy = false } : guard.CreateHandler();
        handler.AllowAutoRedirect = true;
        handler.MaxAutomaticRedirections = 5;
        handler.AutomaticDecompression = DecompressionMethods.None;
        var http = new HttpClient(handler, disposeHandler: true) { Timeout = TimeSpan.FromMinutes(2) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        return http;
    }

    public static AppException? HostError(Exception e)
    {
        for (var inner = e; inner is not null; inner = inner.InnerException)
            if (inner is AppException { Reason: "KNOWLEDGE_CONNECTOR_HOST" } app) return app;
        return null;
    }
}
