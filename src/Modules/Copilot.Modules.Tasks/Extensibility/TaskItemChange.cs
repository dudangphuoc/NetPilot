namespace Copilot.Modules.Tasks.Extensibility;

public sealed record TaskItemChange(Guid WorkspaceId, Guid ItemId, Guid? ProjectId, string Key, string Title, int Version, bool Created,
    IReadOnlyList<TaskFieldChange> Fields, Guid? ActorPersonId, DateTimeOffset At);
