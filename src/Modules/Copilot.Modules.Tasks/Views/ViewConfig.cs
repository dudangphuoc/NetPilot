namespace Copilot.Modules.Tasks.Views;

public sealed record ViewConfig(string? Filter = null, string? Sort = null, string? GroupBy = null, string? ColumnField = null,
    string[]? VisibleFields = null, string? StartField = null, string? TargetField = null, string? Zoom = null);
