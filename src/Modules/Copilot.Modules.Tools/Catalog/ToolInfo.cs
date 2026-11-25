namespace Copilot.Modules.Tools.Catalog;

/// <summary>A tool as the catalog shows it.</summary>
public sealed record ToolInfo(string Name, string Description, string JsonSchema, bool SideEffect, string Source);
