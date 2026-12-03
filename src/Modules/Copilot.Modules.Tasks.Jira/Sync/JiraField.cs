namespace Copilot.Modules.Tasks.Jira.Sync;

public static class JiraField
{
    public const string Title = "title";
    public const string Description = "description";
    public const string Status = "status";
    public const string Assignee = "assignee";
    public const string Priority = "priority";
    public const string Due = "due";
    public const string Estimate = "estimate";
    public const string StoryPoints = "story_points";
    public const string Labels = "labels";

    public static readonly string[] All = [Title, Description, Status, Assignee, Priority, Due, Estimate, StoryPoints, Labels];

    public static readonly string[] Requested =
        ["summary", "description", "status", "assignee", "reporter", "priority", "duedate", "labels", "timeoriginalestimate", "updated", "created", "project", "comment", "worklog"];

    public static IReadOnlyList<string> RequestedWith(string storyPointField) => storyPointField.Length == 0 ? Requested : [.. Requested, storyPointField];

    public static string? OfItemField(string itemField) => itemField switch
    {
        "title" => Title,
        "description" => Description,
        "status" => Status,
        "assignee_person_id" => Assignee,
        "priority" => Priority,
        "due_at" => Due,
        "estimate_seconds" => Estimate,
        "story_points" => StoryPoints,
        "labels" => Labels,
        _ => null,
    };
}
