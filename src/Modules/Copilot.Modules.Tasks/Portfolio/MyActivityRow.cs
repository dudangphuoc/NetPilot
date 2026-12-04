namespace Copilot.Modules.Tasks.Portfolio;

public sealed record MyActivityRow(Guid Id, Guid ItemId, Guid ProjectId, string ProjectKey, string ItemKey, string ItemTitle, string Field, string? Old,
    string? New, string Source, DateTimeOffset At);
