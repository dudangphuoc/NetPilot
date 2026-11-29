namespace Copilot.Modules.Knowledge.Graph;

public sealed record GraphRelation(string From, string Type, string To, Guid SourceId);
