namespace Copilot.Modules.Tasks.Extensibility;

public static class TaskFeatures
{
    public const string Core = "tasks";
    public const string Jira = "tasks-jira";
    public const string GitHub = "tasks-github";
    public const string History = "tasks-history";
    public const string Reports = "tasks-reports";
    public const string Quality = "tasks-quality";

    public static readonly string[] All = [Core, Jira, GitHub, History, Reports, Quality];
}
