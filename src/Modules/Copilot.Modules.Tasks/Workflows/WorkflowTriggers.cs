namespace Copilot.Modules.Tasks.Workflows;

public static class WorkflowTriggers
{
    public const string ItemAdded = "item_added";
    public const string ItemReopened = "item_reopened";
    public const string ItemClosed = "item_closed";
    public const string JiraStatusChanged = "jira_status_changed";

    public static readonly string[] All = [ItemAdded, ItemReopened, ItemClosed, "pr_linked", "pr_merged", "review_approved", "changes_requested", JiraStatusChanged];

    public static string? ForStatus(string oldCategory, string newCategory) =>
        oldCategory == newCategory ? null : newCategory == "done" ? ItemClosed : oldCategory == "done" ? ItemReopened : null;
}
