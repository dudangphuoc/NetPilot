namespace Copilot.Modules.Tasks.Persistence;

public sealed record WorklogRow(Guid Id, Guid ItemId, Guid? PersonId, string? PersonName, int Seconds, DateTimeOffset StartedAt, string Source,
    string? ExternalId, string Note, string? PushError);
