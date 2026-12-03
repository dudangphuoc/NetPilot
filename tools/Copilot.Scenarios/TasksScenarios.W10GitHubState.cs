namespace Copilot.Scenarios;

public sealed class TasksGitHubModeState
{
    public Guid Workspace { get; } = Guid.CreateVersion7();
    public Guid Global { get; set; }
    public Guid RepoId { get; set; }
    public Guid ItemId { get; set; }
    public string ItemKey { get; set; } = "";
}
