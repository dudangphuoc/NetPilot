namespace Copilot.Modules.Runs.Persistence;

public sealed record CompactionRow(Guid Id, Guid UptoMessageId, string Trigger, string Status, string Summary, int Messages, long TokensBefore,
    long TokensAfter, string Model, string Error, DateTimeOffset CreatedAt, DateTimeOffset? DoneAt);
