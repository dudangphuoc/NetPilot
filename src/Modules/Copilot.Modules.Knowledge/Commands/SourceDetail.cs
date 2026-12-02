using Copilot.Modules.Knowledge.Persistence;
using Copilot.Modules.Knowledge.Stores;

namespace Copilot.Modules.Knowledge.Commands;

public sealed record SourceDetail(SourceRow Source, List<VectorChunk> Chunks);
