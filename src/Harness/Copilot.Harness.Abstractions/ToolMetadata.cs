using Microsoft.Extensions.AI;

namespace Copilot.Harness;

/// <summary>Copilot metadata carried in AIFunction.AdditionalProperties.</summary>
public static class ToolMetadata
{
    public const string SideEffectKey = "copilot.side_effect";

    public static bool IsSideEffect(AITool tool) =>
        tool.AdditionalProperties.TryGetValue(SideEffectKey, out var v) && v is true;
}
