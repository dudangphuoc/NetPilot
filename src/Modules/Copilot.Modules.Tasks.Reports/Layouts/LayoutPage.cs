namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed record LayoutPage(string? Size = null, string? Orientation = null, int? MarginMm = null, List<LayoutBlock>? Header = null,
    List<LayoutBlock>? Footer = null, string? PageNumbers = null, string? Accent = null);
