using System.Net;
using System.Text;

namespace Copilot.Spikes;

/// <summary>Tiny HTTP server answering canned bodies, so provider wire formats can be exercised without keys.</summary>
public sealed class MockServer : IAsyncDisposable
{
    private readonly HttpListener _listener = new();
    private readonly Func<string, string, (string ContentType, string Body)> _answer;
    private readonly Task _loop;

    public MockServer(int port, Func<string, string, (string ContentType, string Body)> answer)
    {
        _answer = answer;
        _listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        _listener.Start();
        _loop = Task.Run(Loop);
    }

    public List<string> Requests { get; } = [];

    private async Task Loop()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext ctx;
            try { ctx = await _listener.GetContextAsync(); } catch { return; }
            using var reader = new StreamReader(ctx.Request.InputStream, Encoding.UTF8);
            var body = await reader.ReadToEndAsync();
            lock (Requests) Requests.Add(body);
            var (type, text) = _answer(ctx.Request.Url!.AbsolutePath, body);
            var bytes = Encoding.UTF8.GetBytes(text);
            ctx.Response.ContentType = type;
            ctx.Response.ContentLength64 = bytes.Length;
            await ctx.Response.OutputStream.WriteAsync(bytes);
            ctx.Response.Close();
        }
    }

    public async ValueTask DisposeAsync()
    {
        _listener.Stop();
        await _loop;
    }
}
