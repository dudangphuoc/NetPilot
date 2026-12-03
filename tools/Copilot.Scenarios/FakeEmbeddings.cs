using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Copilot.Modules.Knowledge.Ingestion;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Scenarios;

public sealed class FakeEmbeddings : HttpMessageHandler
{
    public static void RegisterKnowledge(IServiceCollection services, IConfiguration config)
    {
        Copilot.Modules.Knowledge.KnowledgeModule.Register(services, config);
        if (config["Knowledge:EmbeddingEndpoint"] is null)
            services.AddSingleton(new EmbeddingClient(new HttpClient(new FakeEmbeddings()), "http://embeddings.test/v1", "fake-embed"));
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!;
        var data = new JsonArray();
        var index = 0;
        foreach (var input in body["input"]!.AsArray())
            data.Add((JsonNode)new JsonObject { ["index"] = index++, ["embedding"] = new JsonArray([.. Vector(input!.GetValue<string>()).Select(v => (JsonNode?)v)]) });
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(new JsonObject { ["data"] = data }.ToJsonString(), Encoding.UTF8, "application/json"),
        };
    }

    private static float[] Vector(string text)
    {
        var v = new float[EmbeddingClient.Dimensions];
        var word = new StringBuilder();
        foreach (var c in text.ToLowerInvariant().Append(' '))
        {
            if (char.IsLetterOrDigit(c)) { word.Append(c); continue; }
            if (word.Length > 0) v[Bucket(word.ToString())] += 1;
            word.Clear();
        }
        var norm = MathF.Sqrt(v.Sum(x => x * x));
        if (norm == 0) v[0] = 1;
        else for (var i = 0; i < v.Length; i++) v[i] /= norm;
        return v;
    }

    private static int Bucket(string word)
    {
        var hash = 2166136261u;
        foreach (var c in word) hash = (hash ^ c) * 16777619u;
        return (int)(hash % EmbeddingClient.Dimensions);
    }
}
