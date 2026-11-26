namespace Copilot.Harness;

/// <summary>A named bundle of tools (C-28): dynamic experts discover it with tool_search and load it by key; Keywords
/// drive the preload from the user's first message.</summary>
public sealed record ToolPlugin(string Key, string Name, string Description, IReadOnlyList<string> Tools, IReadOnlyList<string> Keywords);
