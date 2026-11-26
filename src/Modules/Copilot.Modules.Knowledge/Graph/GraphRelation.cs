namespace Copilot.Modules.Knowledge.Graph;

/// <summary>A typed edge between two entities, with the source document it came from.</summary>
public sealed record GraphRelation(string From, string Type, string To, Guid SourceId);
