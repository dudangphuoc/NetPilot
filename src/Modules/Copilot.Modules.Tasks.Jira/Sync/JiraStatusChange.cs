namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed record JiraStatusChange(DateTimeOffset At, string? From, string To)
{
    public string FromCategory { get; init; } = "todo";
    public string ToCategory { get; init; } = "todo";
}
