namespace Copilot.Modules.Tasks.History.Persistence;

public sealed record ReleaseTaskRow(Guid ItemId, string Key, string Body, DateTimeOffset At);
