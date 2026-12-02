namespace Copilot.Modules.Knowledge.Persistence;

public sealed record ConnectorRunRow(Guid Id, Guid ConnectorId, string Status, string Trigger, string Cursor, int Added, int Updated, int Deleted, int Skipped,
    int Failed, string Error, DateTimeOffset StartedAt, DateTimeOffset? FinishedAt);
