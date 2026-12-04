namespace Copilot.Modules.Tasks.Views;

public sealed record ViewQuickFilter(string Search, string[] Statuses, Guid[] AssigneeIds, bool Me, string[] Labels, string[] Priorities, Guid[] IterationIds,
    bool CurrentIteration, string[] Types, DateOnly? DueFrom, DateOnly? DueTo)
{
    public static readonly ViewQuickFilter None = new("", [], [], false, [], [], [], false, [], null, null);

    public bool AssigneeFilter => Me || AssigneeIds.Length > 0;

    public bool IterationFilter => CurrentIteration || IterationIds.Length > 0;

    public string[] Terms => [.. Search.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];

    public static string[] Lower(string[] values) => [.. values.Select(v => v.Trim().ToLowerInvariant()).Where(v => v.Length > 0)];
}
