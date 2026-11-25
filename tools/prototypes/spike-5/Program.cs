using System.Diagnostics;
using Copilot.Contracts.V1;
using Grpc.Core;
using Grpc.Net.Client;
using Grpc.Net.Client.Web;

// S5: long gRPC-Web server stream from an AOT host over HTTP/1.1 (browser-like); memory over time and cancellation.
var minutes = args.Length > 0 ? double.Parse(args[0], System.Globalization.CultureInfo.InvariantCulture) : 3;
var builder = WebApplication.CreateSlimBuilder();
builder.WebHost.UseUrls("http://127.0.0.1:5305");
builder.Logging.ClearProviders();
builder.Services.AddGrpc();
builder.Services.AddSingleton<StreamStats>();
var app = builder.Build();
app.UseGrpcWeb(new GrpcWebOptions { DefaultEnabled = true });
app.MapGrpcService<HeartbeatChat>();
await app.StartAsync();

var stats = app.Services.GetRequiredService<StreamStats>();
using var channel = GrpcChannel.ForAddress("http://127.0.0.1:5305", new GrpcChannelOptions
{
    HttpHandler = new GrpcWebHandler(GrpcWebMode.GrpcWebText, new HttpClientHandler()) { HttpVersion = new Version(1, 1) },
});
var client = new ChatService.ChatServiceClient(channel);

using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2)))
{
    var got = 0;
    try { await foreach (var _ in client.Stream(new StreamRequest { Agent = "hb" }, cancellationToken: cts.Token).ResponseStream.ReadAllAsync(cts.Token)) got++; }
    catch (RpcException e) when (e.StatusCode == StatusCode.Cancelled) { }
    await Task.Delay(500);
    Console.WriteLine($"[cancel] client got {got} events, server saw cancellation={stats.Cancelled > 0}, active={stats.Active}");
}

var sw = Stopwatch.StartNew();
long received = 0, lastSeq = 0, gaps = 0;
using var run = new CancellationTokenSource(TimeSpan.FromMinutes(minutes));
var reporter = Task.Run(async () =>
{
    while (!run.IsCancellationRequested)
    {
        try { await Task.Delay(TimeSpan.FromSeconds(30), run.Token); } catch (OperationCanceledException) { break; }
        Console.WriteLine($"[t={sw.Elapsed.TotalSeconds,5:0}s] events={received} gaps={gaps} rss={Environment.WorkingSet / 1048576} MB gc={GC.GetTotalMemory(false) / 1048576} MB");
    }
});
try
{
    await foreach (var r in client.Stream(new StreamRequest { Agent = "hb" }, cancellationToken: run.Token).ResponseStream.ReadAllAsync(run.Token))
    {
        if (r.Event.Seq != lastSeq + 1) gaps++;
        lastSeq = r.Event.Seq;
        received++;
    }
}
catch (RpcException e) when (e.StatusCode == StatusCode.Cancelled) { }
await reporter;
await Task.Delay(500);
Console.WriteLine($"[done] {sw.Elapsed.TotalSeconds:0}s events={received} gaps={gaps} rate={received / sw.Elapsed.TotalSeconds:0}/s rss={Environment.WorkingSet / 1048576} MB active={stats.Active}");
await app.StopAsync();
return gaps == 0 && received > 0 && stats.Active == 0 ? 0 : 1;

sealed class StreamStats
{
    public int Active;
    public int Cancelled;
}

sealed class HeartbeatChat(StreamStats stats) : ChatService.ChatServiceBase
{
    public override async Task Stream(StreamRequest request, IServerStreamWriter<StreamResponse> responseStream, ServerCallContext context)
    {
        Interlocked.Increment(ref stats.Active);
        try
        {
            for (long seq = 1; ; seq++)
            {
                var ev = new AgentEvent { RunId = "hb", Seq = seq };
                if (seq % 10 == 0) ev.Heartbeat = new Heartbeat(); else ev.TextDelta = new TextDelta { MessageId = "m", Delta = "xin chào " + seq };
                await responseStream.WriteAsync(new StreamResponse { Event = ev }, context.CancellationToken);
                await Task.Delay(10, context.CancellationToken);
            }
        }
        catch (OperationCanceledException) { Interlocked.Increment(ref stats.Cancelled); }
        finally { Interlocked.Decrement(ref stats.Active); }
    }
}
