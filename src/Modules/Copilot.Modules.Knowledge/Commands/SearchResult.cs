using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

/// <summary>Chunks ranked by similarity and graph facts (entity, relation, entity) near the query.</summary>
public sealed record SearchResult(List<HitRow> Hits, List<string[]> Related);
