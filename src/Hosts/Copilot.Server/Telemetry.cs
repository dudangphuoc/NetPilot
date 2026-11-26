using Copilot.Harness;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Copilot.Server;

/// <summary>OTLP traces (FIX-04) when OTEL_EXPORTER_OTLP_ENDPOINT is set: Copilot spans (runs, model and tool calls,
/// governance, providers, CQRS) plus incoming HTTP / gRPC-Web and outgoing HTTP. Without it nothing is registered.</summary>
public static class Telemetry
{
    public static IServiceCollection AddCopilotTelemetry(this IServiceCollection services, IConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(configuration["OTEL_EXPORTER_OTLP_ENDPOINT"])) return services;
        services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService(configuration["OTEL_SERVICE_NAME"] ?? "copilot-server"))
            .WithTracing(t => t
                .AddSource(HarnessTelemetry.Name, "Copilot.Cqrs")
                .AddAspNetCoreInstrumentation(o => o.Filter = http => !http.Request.Path.StartsWithSegments("/health"))
                .AddHttpClientInstrumentation()
                .AddOtlpExporter());
        return services;
    }
}
