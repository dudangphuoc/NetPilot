namespace Copilot.Scenarios;

public sealed class TasksGitHubState
{
    public Guid ItemId { get; set; }
    public string ItemKey { get; set; } = "";
    public Guid RepoId { get; set; }
    public Guid PrId { get; set; }
    public string HeadSha { get; set; } = "";
}
