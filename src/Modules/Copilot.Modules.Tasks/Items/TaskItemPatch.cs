namespace Copilot.Modules.Tasks.Items;

public sealed record TaskItemPatch(Guid WorkspaceId, Guid ItemId, TaskItemFields Fields)
{
    public int? ExpectedVersion { get; init; }
    public Guid? ActorPersonId { get; init; }
    public DateTimeOffset? At { get; init; }
}
