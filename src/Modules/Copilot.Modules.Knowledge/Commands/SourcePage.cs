using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

public sealed record SourcePage(List<SourceRow> Sources, bool More, SourceCountsRow Counts);
