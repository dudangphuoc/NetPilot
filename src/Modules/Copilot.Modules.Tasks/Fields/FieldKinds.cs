namespace Copilot.Modules.Tasks.Fields;

public static class FieldKinds
{
    public const string Status = "status";
    public const string Iteration = "iteration";
    public const string Number = "number";
    public const string Date = "date";
    public const string Text = "text";
    public const string SingleSelect = "single_select";
    public const string SubIssuesProgress = "sub_issues_progress";
    public const string Builtin = "builtin";

    public static bool IsCreatable(string kind) => kind is Status or Iteration or Number or Date or Text or SingleSelect or SubIssuesProgress;

    public static bool IsDeletable(string kind) => kind is not (Status or Builtin or SubIssuesProgress);

    public static bool HasOptions(string kind) => kind is Status or SingleSelect;
}
