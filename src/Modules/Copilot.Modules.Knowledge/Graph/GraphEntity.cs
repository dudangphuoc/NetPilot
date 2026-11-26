namespace Copilot.Modules.Knowledge.Graph;

/// <summary>A graph entity; Key is the normalized (lower-case) name identifying it in a workspace.</summary>
public sealed record GraphEntity(string Key, string Name, string Type);
