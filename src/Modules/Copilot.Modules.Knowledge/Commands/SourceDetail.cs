using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

/// <summary>A source with its chunks (text + embedding).</summary>
public sealed record SourceDetail(SourceRow Source, List<ChunkRow> Chunks);
