using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

public sealed record SourceDetail(SourceRow Source, List<ChunkRow> Chunks);
