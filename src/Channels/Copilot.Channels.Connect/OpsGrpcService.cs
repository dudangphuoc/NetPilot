using System.Diagnostics;
using System.Text.Json;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Providers.Runtime;
using Copilot.Security;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.Extensions.Configuration;
using Npgsql;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

/// <summary>OpsService: live checks of what this node depends on — Postgres, the default model endpoint (Ollama on the
/// infra host) and the WireGuard handshake written by the container entrypoint to /tmp/wg-status.</summary>
public sealed class OpsGrpcService(IMediator mediator, ICurrentUser user, DataSources data, ProviderHttp http, IConfiguration configuration, IClock clock,
    IEnumerable<ModuleDescriptor> modules, ServiceChecks checks,
    FlowStats flow) : V1.OpsService.OpsServiceBase
{

    public override async Task<V1.GetInfraStatusResponse> GetInfraStatus(V1.GetInfraStatusRequest request, ServerCallContext context)
    {
        if (!user.IsInstanceAdmin && !user.IsSystem) throw new ForbiddenException("IAM_PERMISSION_DENIED", "Instance admins only");
        var ct = context.CancellationToken;
        var response = new V1.GetInfraStatusResponse
        {
            Node = Environment.MachineName, StartedAt = Timestamp.FromDateTime(Process.GetCurrentProcess().StartTime.ToUniversalTime()),
            ModelEndpoint = configuration["Providers:Default:Endpoint"] ?? "",
            OverlayAddress = Environment.GetEnvironmentVariable("WG_ADDR") ?? "", HubEndpoint = Environment.GetEnvironmentVariable("WG_HUB_ENDPOINT") ?? "",
            HandshakeAgeSeconds = HandshakeAge(),
        };
        response.Modules.AddRange(modules.Select(m => $"{m.Layer} {m.Key}"));
        (response.Database, response.MigrationsApplied) = await DatabaseAsync(ct);
        (response.Model, var models) = await ModelAsync(response.ModelEndpoint, ct);
        response.Models.AddRange(models);
        response.Services.AddRange(await checks.RunAsync(models, ct));
        return response;
    }

    public override async Task<V1.GetFlowStatsResponse> GetFlowStats(V1.GetFlowStatsRequest request, ServerCallContext context)
    {
        if (!user.IsInstanceAdmin && !user.IsSystem) throw new ForbiddenException("IAM_PERMISSION_DENIED", "Instance admins only");
        return await flow.ReadAsync(request.Minutes, context.CancellationToken);
    }

    public override async Task<V1.GetPublicStatusResponse> GetPublicStatus(V1.GetPublicStatusRequest request, ServerCallContext context)
    {
        var s = await mediator.Query(new Modules.Runs.Status.GetPublicStatusQuery(), context.CancellationToken);
        var response = new V1.GetPublicStatusResponse
        {
            Operational = s.Operational, UptimeSeconds = s.UptimeSeconds, Runs24H = s.Runs, ToolCalls24H = s.ToolCalls, ActiveUsers24H = s.ActiveUsers,
            McpSessions24H = s.McpSessions, MedianRunMs24H = s.MedianRunMs, CheckedAt = Google.Protobuf.WellKnownTypes.Timestamp.FromDateTimeOffset(s.CheckedAt),
        };
        response.RunsByHour.AddRange(s.RunsByHour);
        return response;
    }

    private async Task<(V1.CheckResult, int)> DatabaseAsync(CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            await using var conn = await data.Write.OpenConnectionAsync(ct);
            await using var cmd = new NpgsqlCommand("SELECT count(*) FROM platform.migrations", conn);
            var applied = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct), System.Globalization.CultureInfo.InvariantCulture);
            return (new V1.CheckResult { Ok = true, LatencyMs = Ms(started), Detail = conn.Host + ":" + conn.Port }, applied);
        }
        catch (Exception e) when (e is NpgsqlException or InvalidOperationException or TimeoutException)
        {
            return (new V1.CheckResult { Ok = false, LatencyMs = Ms(started), Detail = e.Message }, 0);
        }
    }

    private async Task<(V1.CheckResult, List<string>)> ModelAsync(string endpoint, CancellationToken ct)
    {
        if (endpoint.Length == 0) return (new V1.CheckResult { Ok = false, Detail = "Providers:Default:Endpoint is empty — only BYOK connections" }, []);
        var started = Stopwatch.GetTimestamp();
        try
        {
            using var client = http.Create(TimeSpan.FromSeconds(5));
            using var doc = JsonDocument.Parse(await client.GetStringAsync(endpoint.TrimEnd('/') + "/models", ct));
            List<string> ids = [.. doc.RootElement.GetProperty("data").EnumerateArray().Select(m => m.GetProperty("id").GetString() ?? "")];
            return (new V1.CheckResult { Ok = true, LatencyMs = Ms(started), Detail = $"{ids.Count} model(s)" }, ids);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException)
        {
            return (new V1.CheckResult { Ok = false, LatencyMs = Ms(started), Detail = e.Message }, []);
        }
    }

    /// <summary>/tmp/wg-status holds `wg show wg0 latest-handshakes` (peer, unix seconds) from the entrypoint.</summary>
    private long HandshakeAge()
    {
        try
        {
            var line = File.ReadAllText("/tmp/wg-status").Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            var seconds = line is null ? 0 : long.Parse(line.Split('\t')[^1], System.Globalization.CultureInfo.InvariantCulture);
            return seconds == 0 ? -1 : clock.UtcNow.ToUnixTimeSeconds() - seconds;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) { return -1; }
    }

    private static long Ms(long started) => (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds;
}
