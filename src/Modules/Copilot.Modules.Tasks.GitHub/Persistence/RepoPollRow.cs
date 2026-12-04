namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record RepoPollRow(string? PollEtag, DateTimeOffset? PollCursor);
