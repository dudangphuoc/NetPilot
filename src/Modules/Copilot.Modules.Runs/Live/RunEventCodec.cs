using System.Text.Json;
using Copilot.Harness;
using Copilot.Modules.Runs.Recording;

namespace Copilot.Modules.Runs.Live;

/// <summary>Stored event (type name + JSON) back to a RunEvent, for replay.</summary>
public static class RunEventCodec
{
    public static RunEvent? Decode(string type, string payload) => type switch
    {
        nameof(RunStarted) => JsonSerializer.Deserialize(payload, RunsJson.Default.RunStarted),
        nameof(StepStarted) => JsonSerializer.Deserialize(payload, RunsJson.Default.StepStarted),
        nameof(StepFinished) => JsonSerializer.Deserialize(payload, RunsJson.Default.StepFinished),
        nameof(TextDelta) => JsonSerializer.Deserialize(payload, RunsJson.Default.TextDelta),
        nameof(ReasoningDelta) => JsonSerializer.Deserialize(payload, RunsJson.Default.ReasoningDelta),
        nameof(ToolCallStarted) => JsonSerializer.Deserialize(payload, RunsJson.Default.ToolCallStarted),
        nameof(ToolCallArguments) => JsonSerializer.Deserialize(payload, RunsJson.Default.ToolCallArguments),
        nameof(ToolCallCompleted) => JsonSerializer.Deserialize(payload, RunsJson.Default.ToolCallCompleted),
        nameof(ClientToolRequested) => JsonSerializer.Deserialize(payload, RunsJson.Default.ClientToolRequested),
        nameof(ApprovalRequested) => JsonSerializer.Deserialize(payload, RunsJson.Default.ApprovalRequested),
        nameof(ApprovalResolved) => JsonSerializer.Deserialize(payload, RunsJson.Default.ApprovalResolved),
        nameof(RunSuspended) => JsonSerializer.Deserialize(payload, RunsJson.Default.RunSuspended),
        nameof(RunFinished) => JsonSerializer.Deserialize(payload, RunsJson.Default.RunFinished),
        nameof(RunFailed) => JsonSerializer.Deserialize(payload, RunsJson.Default.RunFailed),
        nameof(NodeEntered) => JsonSerializer.Deserialize(payload, RunsJson.Default.NodeEntered),
        nameof(NodeExited) => JsonSerializer.Deserialize(payload, RunsJson.Default.NodeExited),
        _ => null,
    };

    /// <summary>A stream ends after these: the run finished, failed, or waits for someone.</summary>
    public static bool EndsStream(RunEvent e) => e is RunFinished or RunFailed or RunSuspended;
}
