namespace Copilot.Modules.Tasks.History.Releases;

public sealed record ReleaseSources(List<ReleaseItemDetailRow> Items, Dictionary<Guid, ReleaseJiraLinkRow> Jira, List<string> Knowledge)
{
    public static readonly ReleaseSources None = new([], [], []);
}
