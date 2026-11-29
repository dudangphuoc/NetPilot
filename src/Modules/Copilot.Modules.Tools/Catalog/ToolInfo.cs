namespace Copilot.Modules.Tools.Catalog;

public sealed record ToolInfo(string Name, string Description, string JsonSchema, bool SideEffect, string Source);
