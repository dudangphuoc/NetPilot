using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Views;
using Copilot.Modules.Tasks.Workflows;

namespace Copilot.Modules.Tasks.Templates;

public static class ProjectTemplates
{
    public const string None = "none";
    public const string WeeklyDelivery = "weekly_delivery";
    public const string BuiltinKind = "builtin";
    public const string UserKind = "user";
    public const int FirstIterations = 3;
    public const int IterationDays = 14;
    public const string SubIssues = "Sub-issues progress";

    public static readonly string[] Leading = ["Title", "Assignees"];
    public static readonly string[] Trailing = ["Labels", "Repository", "Linked pull requests", "Story points", "Parent issue"];

    public static readonly ProjectTemplate[] All =
    [
        new("team_planning", "Team planning", "Plan iterations with a backlog, a team board and a roadmap",
            [Status("Todo", "In progress", "Done"), Iteration(), Plain("Estimate", FieldKinds.Number), Select("Priority", "P0", "P1", "P2"),
                Select("Size", "XS", "S", "M", "L", "XL")],
            [Table("Backlog"), Board("Team board"), Table("Current iteration", "iteration:@current"), new("Roadmap", ViewLayouts.Roadmap)],
            [new(WorkflowTriggers.ItemAdded, "Todo"), new(WorkflowTriggers.ItemClosed, "Done"), new("pr_merged", "Done"), new(WorkflowTriggers.ItemReopened, "Todo")]),
        new("kanban", "Kanban", "Move work across columns from backlog to done",
            [Status("Backlog", "Ready", "In progress", "In review", "Done")],
            [Board("Board"), Table("Table")],
            [new(WorkflowTriggers.ItemAdded, "Backlog"), new("pr_linked", "In review"), new("pr_merged", "Done"), new(WorkflowTriggers.ItemClosed, "Done")]),
        new("feature_release", "Feature release", "Ship a release with a prioritized backlog, a status board and a roadmap",
            [Status("Todo", "In progress", "Done"), Iteration(), Plain("Release", FieldKinds.SingleSelect), Plain("Start date", FieldKinds.Date),
                Plain("Target date", FieldKinds.Date)],
            [Table("Prioritized backlog"), Board("Status board"), new("Roadmap", ViewLayouts.Roadmap, null, "Start date", "Target date"), Table("Bugs", "label:bug")],
            [new(WorkflowTriggers.ItemAdded, "Todo"), new("pr_merged", "Done")]),
        new("bug_tracker", "Bug tracker", "Triage and fix bugs by severity and priority",
            [Status("Needs triage", "Todo", "In progress", "Done"), Select("Severity", "Critical", "High", "Medium", "Low"), Select("Priority", "P0", "P1", "P2")],
            [Table("Triage", "status:\"Needs triage\""), Board("Board"), Table("My items", "assignee:@me")],
            [new(WorkflowTriggers.ItemAdded, "Needs triage"), new("pr_merged", "Done"), new(WorkflowTriggers.ItemReopened, "Todo")]),
        new("blank_table", "Table", "Start from an empty table", [Status("Todo", "In progress", "Done")], [Table("View 1")], []),
        new("blank_board", "Board", "Start from an empty board", [Status("Todo", "In progress", "Done")], [Board("View 1")], []),
        new("blank_roadmap", "Roadmap", "Start from an empty roadmap",
            [Status("Todo", "In progress", "Done"), Plain("Start date", FieldKinds.Date), Plain("Target date", FieldKinds.Date)],
            [new("View 1", ViewLayouts.Roadmap, null, "Start date", "Target date")], []),
        new(WeeklyDelivery, "Weekly delivery", "Report delivery health, forecasts and decisions every week",
            [Status("Todo", "In progress", "Done"), Select("Health", "On track", "At risk", "Late", "Needs update"), Plain("Owner", FieldKinds.Text),
                Plain("Commitment", FieldKinds.Date), Plain("Forecast", FieldKinds.Date), Plain("Forecast reason", FieldKinds.Text),
                Plain("Decision", FieldKinds.Text), Plain("Recommendation", FieldKinds.Text), Plain("Decision due", FieldKinds.Date),
                Plain("Workstream", FieldKinds.SingleSelect)],
            [Table("Weekly report"), Board("Status board"), new("Timeline", ViewLayouts.Roadmap, null, "Commitment", "Forecast")],
            [new(WorkflowTriggers.ItemAdded, "Todo"), new(WorkflowTriggers.ItemClosed, "Done")]),
    ];

    public static readonly ProjectTemplate Empty = new(None, "None", "No fields and one table view", [], [Table("View 1")], []);

    public static string Default => All[4].Id;

    public static ProjectTemplate? Find(string id) => id == None ? Empty : All.FirstOrDefault(t => t.Id == id);

    private static TemplateField Status(params string[] names) =>
        new("Status", FieldKinds.Status, [.. names.Select(n => new TemplateOption(n, StatusColor(n), StatusCategory(n)))]);

    private static TemplateField Select(string name, params string[] options) =>
        new(name, FieldKinds.SingleSelect, [.. options.Select(o => new TemplateOption(o, "gray"))]);

    private static TemplateField Iteration() => Plain("Iteration", FieldKinds.Iteration);

    private static TemplateField Plain(string name, string kind) => new(name, kind, []);

    private static TemplateView Table(string name, string? filter = null) => new(name, ViewLayouts.Table, filter);

    private static TemplateView Board(string name) => new(name, ViewLayouts.Board);

    private static string StatusCategory(string name) => name switch
    {
        "Done" => "done",
        "In progress" or "In review" => "in_progress",
        _ => "todo",
    };

    private static string StatusColor(string name) => name switch
    {
        "Done" => "purple",
        "In progress" => "yellow",
        "In review" => "blue",
        "Needs triage" => "red",
        _ => "green",
    };
}
