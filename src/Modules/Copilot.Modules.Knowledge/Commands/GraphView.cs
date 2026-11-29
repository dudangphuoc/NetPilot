namespace Copilot.Modules.Knowledge.Commands;

public sealed record GraphView(List<string[]> Edges, int Entities, int Relations);
