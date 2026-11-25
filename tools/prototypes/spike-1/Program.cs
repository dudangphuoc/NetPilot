using System.Diagnostics;
using Copilot.Spikes;
using Microsoft.Extensions.AI;

// S1: IChatClient (MEAI + OpenAI client) in a Native AOT binary: one plain call, one streamed call.
IChatClient client = SpikeEnv.CreateChatClient();

var sw = Stopwatch.StartNew();
var response = await client.GetResponseAsync("Trả lời đúng một từ: thủ đô Việt Nam là gì?");
Console.WriteLine($"[plain] {response.Text.Trim()} | in={response.Usage?.InputTokenCount} out={response.Usage?.OutputTokenCount} | {sw.ElapsedMilliseconds} ms");

sw.Restart();
var updates = 0;
long? firstMs = null;
await foreach (var update in client.GetStreamingResponseAsync("Đếm từ 1 đến 5, cách nhau dấu phẩy."))
{
    if (string.IsNullOrEmpty(update.Text)) continue;
    firstMs ??= sw.ElapsedMilliseconds;
    updates++;
    Console.Write(update.Text);
}
Console.WriteLine();
Console.WriteLine($"[stream] updates={updates} first={firstMs} ms total={sw.ElapsedMilliseconds} ms");
return updates > 1 && response.Text.Length > 0 ? 0 : 1;
