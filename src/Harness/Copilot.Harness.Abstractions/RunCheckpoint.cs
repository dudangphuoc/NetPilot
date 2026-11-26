using Microsoft.Extensions.AI;

namespace Copilot.Harness;

/// <summary>Everything needed to resume a run; saved after every step (20/04 §1).</summary>
public sealed class RunCheckpoint
{
    public required string RunId { get; init; }

    public required string ThreadId { get; init; }

    public required string Agent { get; init; }

    public string? UserId { get; init; }

    public string? WorkspaceId { get; init; }

    /// <summary>Version the run started with; resume uses it so a later publish does not change a running agent.</summary>
    public int AgentVersion { get; set; }

    /// <summary>Engine-specific state, e.g. a serialized MAF AgentSession (C-19).</summary>
    public string? ExternalState { get; set; }

    public RunStatus Status { get; set; }

    public int Step { get; set; }

    public long Seq { get; set; }

    public long InputTokens { get; set; }

    public long OutputTokens { get; set; }

    public List<ChatMessage> Messages { get; init; } = [];

    public List<ClientToolSpec> ClientTools { get; init; } = [];

    /// <summary>Tool names or patterns a dynamic expert loaded during the run (preload + tool_load), C-28.</summary>
    public List<string> LoadedTools { get; init; } = [];

    public List<PendingCall> Pending { get; init; } = [];

    public List<FunctionResultContent> CompletedResults { get; init; } = [];
}
