using Microsoft.Extensions.AI;

namespace Copilot.Modules.Maf.Remote;

public sealed record RunnerCall(IChatClient Chat, IReadOnlyDictionary<string, AIFunction> Tools);
