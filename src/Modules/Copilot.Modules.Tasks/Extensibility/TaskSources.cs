namespace Copilot.Modules.Tasks.Extensibility;

public static class TaskSources
{
    public const string Copilot = "copilot";
    public const string Jira = "jira";
    public const string GitHub = "github";

    public static bool IsKnown(string source) => source is Copilot or Jira or GitHub;
}
