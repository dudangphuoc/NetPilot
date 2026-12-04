namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed record LayoutBody(int Schema, LayoutPage? Page, List<LayoutBlock>? Blocks, string? Language = null);
