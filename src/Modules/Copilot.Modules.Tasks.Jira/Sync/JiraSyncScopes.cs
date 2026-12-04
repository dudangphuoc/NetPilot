namespace Copilot.Modules.Tasks.Jira.Sync;

public static class JiraSyncScopes
{
    public const string Selected = "selected";
    public const string All = "all";

    public static bool Valid(string scope) => scope is Selected or All;
}
