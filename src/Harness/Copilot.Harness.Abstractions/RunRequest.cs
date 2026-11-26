using Microsoft.Extensions.AI;

namespace Copilot.Harness;

/// <summary>Start of a run: agent, thread, new input, client tools; user and workspace pick the BYOK key; Model is the
/// user's pick for this turn; Environment dev | prod (null: prod, C-33).</summary>
public sealed record RunRequest(string Agent, string ThreadId, IReadOnlyList<ChatMessage> Input, IReadOnlyList<ClientToolSpec> ClientTools, string? UserId = null, string? WorkspaceId = null,
    string? RunId = null, string? Model = null, string? Environment = null);
