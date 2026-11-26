namespace Copilot.Modules.Knowledge.Commands;

/// <summary>Graph edges (from key, name, type, relation, to key, name, type, source) and totals.</summary>
public sealed record GraphView(List<string[]> Edges, int Entities, int Relations);
