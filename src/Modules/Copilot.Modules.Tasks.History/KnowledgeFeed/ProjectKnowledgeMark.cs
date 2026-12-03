namespace Copilot.Modules.Tasks.History.KnowledgeFeed;

public sealed record ProjectKnowledgeMark(DateTimeOffset Readme, DateTimeOffset ItemAt, Guid ItemId, DateTimeOffset ReleaseAt, Guid ReleaseId)
{
    public static readonly ProjectKnowledgeMark Start = new(DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, Guid.Empty, DateTimeOffset.UnixEpoch, Guid.Empty);
}
