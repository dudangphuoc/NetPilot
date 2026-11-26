using System.Diagnostics;

namespace Copilot.Harness;

/// <summary>OpenTelemetry spans of the agent runtime (FIX-04): agent.run, agent.model_call, agent.tool_call,
/// governance.decide, provider.attempt. Exported only when the host enables OTLP; otherwise nobody listens.</summary>
public static class HarnessTelemetry
{
    public const string Name = "Copilot.Harness";

    public static readonly ActivitySource Source = new(Name);

    public static Activity? Start(string name, string runId, ActivityKind kind = ActivityKind.Internal)
    {
        var activity = Source.StartActivity(name, kind);
        activity?.SetTag("copilot.run_id", runId);
        return activity;
    }

    public static void Fail(Activity? activity, string code, string? message = null)
    {
        activity?.SetStatus(ActivityStatusCode.Error, message ?? code);
        activity?.SetTag("error.type", code);
    }
}
