using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

public sealed record SearchResult(List<HitRow> Hits, List<string[]> Related);
