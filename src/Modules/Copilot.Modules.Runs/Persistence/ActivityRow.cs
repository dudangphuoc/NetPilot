namespace Copilot.Modules.Runs.Persistence;

public sealed record ActivityRow(string RunId, string Type, string Payload);
