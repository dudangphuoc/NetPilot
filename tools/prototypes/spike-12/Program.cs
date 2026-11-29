using System.Diagnostics;
using Microsoft.ML.Tokenizers;

var sw = Stopwatch.StartNew();
var tokenizer = TiktokenTokenizer.CreateForModel("gpt-4o");
var load = sw.ElapsedMilliseconds;
string[] samples = ["Hello world, this is a test.", "Thời tiết Hà Nội hôm nay thế nào? Trời nắng, 31 độ C.", "{\"city\":\"Hà Nội\",\"temperatureC\":31}"];
foreach (var s in samples)
{
    var n = tokenizer.CountTokens(s);
    Console.WriteLine($"[count] {n,3} tokens | {s.Length,3} chars | chars/token={(double)s.Length / n:0.00} | {s}");
}
Console.WriteLine($"[load] {load} ms");
return tokenizer.CountTokens(samples[0]) > 0 ? 0 : 1;
