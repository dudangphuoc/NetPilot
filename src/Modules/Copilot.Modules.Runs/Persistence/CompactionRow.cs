namespace Copilot.Modules.Runs.Persistence;

/// <summary>A compaction of a thread branch up to UptoMessageId (C-32).</summary>
public sealed record CompactionRow(Guid Id, Guid UptoMessageId, string Trigger, string Status, string Summary, int Messages, long TokensBefore,
    long TokensAfter, string Model, string Error, DateTimeOffset CreatedAt, DateTimeOffset? DoneAt);
