using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

/// <summary>A page of sources, whether more follow (next page: before the last row) and the totals per scope.</summary>
public sealed record SourcePage(List<SourceRow> Sources, bool More, SourceCountsRow Counts);
