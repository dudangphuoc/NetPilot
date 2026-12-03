namespace Copilot.Scenarios;

public sealed class JiraScenarioState(FakeJira jira)
{
    public FakeJira Jira { get; } = jira;
    public Guid Workspace { get; set; }
    public Guid Connection { get; set; }
    public Guid Project { get; set; }
    public Guid LocalItem { get; set; }
}
