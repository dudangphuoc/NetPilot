namespace Copilot.Modules.Tasks.Reports.Layouts;

public sealed record LayoutBinding(string Source, string? Filter = null, Guid? ViewId = null, int? Limit = null);
