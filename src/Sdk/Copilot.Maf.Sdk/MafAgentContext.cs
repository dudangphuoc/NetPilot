using Microsoft.Extensions.AI;

namespace Copilot.Maf.Sdk;

/// <summary>What Copilot hands a MAF agent factory for one run: the chat client (BYOK, quota, trace, governance gate)
/// and the agent's tools (already governed). Build the AIAgent from these, not from your own client.</summary>
public sealed record MafAgentContext(IChatClient ChatClient, IReadOnlyList<AITool> Tools, IServiceProvider Services, string? WorkspaceId, string? UserId);
