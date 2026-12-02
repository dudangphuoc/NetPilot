namespace Copilot.Modules.Knowledge.Persistence;

public sealed record GraphEdgeRow(string From, string To, string Type, Guid SourceId);
