using Microsoft.Extensions.AI;

namespace Copilot.Maf.Sdk;

public sealed record MafAgentContext(IChatClient ChatClient, IReadOnlyList<AITool> Tools, IServiceProvider Services, string? WorkspaceId, string? UserId);
