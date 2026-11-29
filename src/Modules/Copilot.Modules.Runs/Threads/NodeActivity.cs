namespace Copilot.Modules.Runs.Threads;

public sealed record NodeActivity(string Node, string Detail, string Outcome, long DurationMs);
