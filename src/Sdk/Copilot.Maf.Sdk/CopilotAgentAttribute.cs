namespace Copilot.Maf.Sdk;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class CopilotAgentAttribute(string key) : Attribute
{
    public string Key { get; } = key;

    public int Version { get; init; } = 1;

    public string? Name { get; init; }

    public string[] Tools { get; init; } = [];
}
