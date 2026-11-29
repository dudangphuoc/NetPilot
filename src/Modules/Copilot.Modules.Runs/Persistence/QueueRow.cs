namespace Copilot.Modules.Runs.Persistence;

public sealed record QueueRow(Guid Id, string RunId, string Kind, string Payload);
