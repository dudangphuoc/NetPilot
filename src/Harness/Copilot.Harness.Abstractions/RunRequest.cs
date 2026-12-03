using Microsoft.Extensions.AI;

namespace Copilot.Harness;

public sealed record RunRequest(string Agent, string ThreadId, IReadOnlyList<ChatMessage> Input, IReadOnlyList<ClientToolSpec> ClientTools, string? UserId = null, string? WorkspaceId = null,
    string? RunId = null, string? Model = null, string? Environment = null, Guid? ConnectionId = null);
