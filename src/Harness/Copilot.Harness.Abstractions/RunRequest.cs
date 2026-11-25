using Microsoft.Extensions.AI;

namespace Copilot.Harness;

/// <summary>Start of a run: agent key, thread, new input messages, client-side tools offered by the caller; user and
/// workspace pick the BYOK key.</summary>
public sealed record RunRequest(string Agent, string ThreadId, IReadOnlyList<ChatMessage> Input, IReadOnlyList<ClientToolSpec> ClientTools, string? UserId = null, string? WorkspaceId = null,
    string? RunId = null);
