namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed record JiraAttachment(string Id, string Name, string MediaType, long Size)
{
    public Guid? FileId { get; init; }

    public bool Inline { get; init; }
}
