using System.Collections.Concurrent;
using System.Collections.Specialized;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Copilot.Scenarios;

public sealed class FakeHttpServer : IAsyncDisposable
{
    private readonly HttpListener listener = new();
    private readonly ConcurrentDictionary<Task, byte> inflight = new();
    private Task loop = Task.CompletedTask;

    public Uri BaseUri { get; private set; } = new("http://127.0.0.1/");

    public Func<HttpListenerRequest, FakeResponse> Handler { get; set; } = _ => new FakeResponse(404, []);

    public ConcurrentQueue<string> Requests { get; } = new();

    public List<NameValueCollection> Headers { get; } = [];

    public FakeHttpServer Start()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        BaseUri = new Uri($"http://127.0.0.1:{port}/");
        listener.Prefixes.Add(BaseUri.ToString());
        listener.Start();
        loop = AcceptAsync();
        return this;
    }

    private async Task AcceptAsync()
    {
        while (listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync();
            }
            catch (Exception) when (!listener.IsListening)
            {
                return;
            }
            var task = RespondAsync(context);
            inflight.TryAdd(task, 0);
            _ = task.ContinueWith(t => inflight.TryRemove(t, out _), TaskScheduler.Default);
        }
    }

    private async Task RespondAsync(HttpListenerContext context)
    {
        var request = context.Request;
        Requests.Enqueue($"{request.HttpMethod} {request.RawUrl}");
        lock (Headers) Headers.Add(new NameValueCollection(request.Headers));
        FakeResponse reply;
        try
        {
            reply = Handler(request);
        }
        catch (Exception e)
        {
            reply = new FakeResponse(500, Encoding.UTF8.GetBytes($"{e.GetType().Name}: {e.Message}"), "text/plain");
        }
        var response = context.Response;
        try
        {
            response.StatusCode = reply.Status;
            response.ContentType = reply.ContentType;
            foreach (var (name, value) in reply.Headers ?? new Dictionary<string, string>())
                response.AppendHeader(name, value);
            response.ContentLength64 = reply.Body.Length;
            if (reply.Body.Length > 0)
                await response.OutputStream.WriteAsync(reply.Body);
        }
        finally
        {
            response.Close();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (listener.IsListening)
            listener.Stop();
        await loop;
        await Task.WhenAll(inflight.Keys);
        listener.Close();
    }
}
