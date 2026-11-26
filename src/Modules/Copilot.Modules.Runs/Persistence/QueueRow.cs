namespace Copilot.Modules.Runs.Persistence;

/// <summary>A claimed queue job; Payload is the RunRequest or ResumeRequest as JSON.</summary>
public sealed record QueueRow(Guid Id, string RunId, string Kind, string Payload);
