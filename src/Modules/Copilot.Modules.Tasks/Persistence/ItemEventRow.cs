namespace Copilot.Modules.Tasks.Persistence;

public sealed record ItemEventRow(Guid Id, Guid ItemId, string Field, string? Old, string? New, string Source, Guid? ActorPersonId, DateTimeOffset At);
