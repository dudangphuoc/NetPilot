using Microsoft.Extensions.AI;

namespace Copilot.Modules.Maf.Remote;

/// <summary>The chat client and tools one runner pass may use.</summary>
public sealed record RunnerCall(IChatClient Chat, IReadOnlyDictionary<string, AIFunction> Tools);
