using System.Diagnostics;
using Copilot.Data;
using Copilot.Modules.Maf.Remote;
using Copilot.Modules.Providers.Runtime;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

/// <summary>Live checks of the node's other dependencies for the Infra page: file sandbox, vision and embedding models
/// (present on the model endpoint), MAF runner, and the pgvector / Apache AGE extensions.</summary>
public sealed class ServiceChecks(ProviderHttp http, IConfiguration configuration, DataSources data, IServiceProvider services)
{
    public async Task<List<V1.ServiceCheck>> RunAsync(IReadOnlyCollection<string> models, CancellationToken ct)
    {
        var sandbox = configuration["Sandbox:Url"] ?? "http://172.31.91.30:8090/";
        List<V1.ServiceCheck> checks =
        [
            await HttpAsync("Sandbox file", "sandbox", sandbox.TrimEnd('/') + "/health", ct),
            Model("Vision", configuration["Vision:Model"] ?? "qwen2.5vl:7b", configuration["Vision:Endpoint"] ?? "", models),
            Model("Embedding", configuration["Knowledge:EmbeddingModel"] ?? "bge-m3", configuration["Knowledge:EmbeddingEndpoint"] ?? "", models),
            await RunnerAsync(ct),
        ];
        checks.AddRange(await ExtensionsAsync(ct));
        return checks;
    }

    private async Task<V1.ServiceCheck> HttpAsync(string name, string kind, string url, CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            using var client = http.Create(TimeSpan.FromSeconds(3));
            using var response = await client.GetAsync(url, ct);
            return Check(name, kind, url, response.IsSuccessStatusCode, started, $"HTTP {(int)response.StatusCode}");
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { return Check(name, kind, url, false, started, e.Message); }
    }

    private static V1.ServiceCheck Model(string name, string model, string endpoint, IReadOnlyCollection<string> models)
    {
        var found = models.Any(m => m == model || m.StartsWith(model + ":", StringComparison.Ordinal));
        return new V1.ServiceCheck
        {
            Name = name, Kind = "model", Endpoint = endpoint.Length > 0 ? endpoint : "Providers:Default",
            Result = new V1.CheckResult { Ok = found, Detail = found ? model : $"{model} not on the model endpoint" },
        };
    }

    private async Task<V1.ServiceCheck> RunnerAsync(CancellationToken ct)
    {
        var url = configuration["Maf:Runner:Url"] ?? "";
        if (services.GetService<IMafRunnerClient>() is not { } runner) return Check("MAF runner", "runner", "—", false, Stopwatch.GetTimestamp(), "not configured");
        var started = Stopwatch.GetTimestamp();
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(3));
            var hello = await runner.HandshakeAsync(timeout.Token);
            var agents = await runner.ListRunnerAgentsAsync(timeout.Token);
            return Check("MAF runner", "runner", url, true, started, $"{hello.Version} · {string.Join(", ", agents.Agents.Select(a => a.Key + "@" + a.Version))}");
        }
        catch (Exception e) when (e is Grpc.Core.RpcException or OperationCanceledException) { return Check("MAF runner", "runner", url, false, started, e.Message); }
    }

    private async Task<List<V1.ServiceCheck>> ExtensionsAsync(CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        var installed = new Dictionary<string, string>();
        try
        {
            await using var conn = await data.Write.OpenConnectionAsync(ct);
            await using var cmd = new NpgsqlCommand("SELECT extname, extversion FROM pg_extension WHERE extname IN ('vector', 'age')", conn);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) installed[reader.GetString(0)] = reader.GetString(1);
        }
        catch (Exception e) when (e is NpgsqlException or InvalidOperationException) { return [Check("Postgres extensions", "extension", "postgres", false, started, e.Message)]; }
        return [Ext("pgvector", "vector", installed, started), Ext("Apache AGE (graph)", "age", installed, started)];
    }

    private static V1.ServiceCheck Ext(string name, string ext, Dictionary<string, string> installed, long started) =>
        Check(name, "extension", "postgres", installed.ContainsKey(ext), started, installed.TryGetValue(ext, out var v) ? $"{ext} {v}" : $"{ext} not installed");

    private static V1.ServiceCheck Check(string name, string kind, string endpoint, bool ok, long started, string detail) => new()
    {
        Name = name, Kind = kind, Endpoint = endpoint,
        Result = new V1.CheckResult { Ok = ok, LatencyMs = (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds, Detail = detail },
    };
}
