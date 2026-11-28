using System.Text.Json.Serialization;
using Copilot.Harness;

namespace Copilot.Modules.Runs.Recording;

/// <summary>Source-generated JSON for stored run events (payload column).</summary>
[JsonSerializable(typeof(RunStarted))]
[JsonSerializable(typeof(StepStarted))]
[JsonSerializable(typeof(TextDelta))]
[JsonSerializable(typeof(ReasoningDelta))]
[JsonSerializable(typeof(StepFinished))]
[JsonSerializable(typeof(ToolCallStarted))]
[JsonSerializable(typeof(ToolCallArguments))]
[JsonSerializable(typeof(ToolCallCompleted))]
[JsonSerializable(typeof(ClientToolRequested))]
[JsonSerializable(typeof(ApprovalRequested))]
[JsonSerializable(typeof(ApprovalResolved))]
[JsonSerializable(typeof(RunSuspended))]
[JsonSerializable(typeof(RunFinished))]
[JsonSerializable(typeof(RunFailed))]
[JsonSerializable(typeof(NodeEntered))]
[JsonSerializable(typeof(NodeExited))]
[JsonSerializable(typeof(Mcp.ExternalMessage))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
public sealed partial class RunsJson : JsonSerializerContext;
