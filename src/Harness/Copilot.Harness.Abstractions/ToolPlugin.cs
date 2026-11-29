namespace Copilot.Harness;

public sealed record ToolPlugin(string Key, string Name, string Description, IReadOnlyList<string> Tools, IReadOnlyList<string> Keywords);
