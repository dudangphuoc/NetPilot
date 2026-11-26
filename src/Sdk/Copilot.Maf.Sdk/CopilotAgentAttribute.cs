namespace Copilot.Maf.Sdk;

/// <summary>Marks a public static factory `AIAgent Create(MafAgentContext ctx)` in an assembly the MAF runner loads
/// from its plugins folder (C-30): key, version and the host tool patterns the agent may use.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class CopilotAgentAttribute(string key) : Attribute
{
    public string Key { get; } = key;

    public int Version { get; init; } = 1;

    public string? Name { get; init; }

    public string[] Tools { get; init; } = [];
}
