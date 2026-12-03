namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed record LayoutBlock(string Id, string Type, string? Text = null, int? Level = null, string? Tone = null, LayoutBinding? Binding = null,
    List<LayoutColumn>? Columns = null, bool? Numbered = null, List<List<string>>? Rows = null, Guid? FileId = null);
