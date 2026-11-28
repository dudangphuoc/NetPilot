namespace Copilot.Modules.Runs.Threads;

/// <summary>A node of a past turn's run graph (C-51): route / work / check, its input and how it ended.</summary>
public sealed record NodeActivity(string Node, string Detail, string Outcome, long DurationMs);
