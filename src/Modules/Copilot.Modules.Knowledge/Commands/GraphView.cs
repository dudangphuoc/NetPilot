using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

public sealed record GraphView(List<GraphNodeRow> Nodes, List<GraphEdgeRow> Edges, int Entities, int Relations, List<GraphTypeRow> Types, bool Truncated);
