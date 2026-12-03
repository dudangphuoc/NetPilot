namespace Copilot.Modules.Tasks.Quality.Persistence;

public sealed record DoneTaskRow(Guid ItemId, Guid PersonId, DateTimeOffset DoneAt, DateTimeOffset? DueAt, DateTimeOffset? InProgressAt, bool Reopened);
