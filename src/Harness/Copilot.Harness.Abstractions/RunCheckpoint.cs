using Microsoft.Extensions.AI;

namespace Copilot.Harness;

/// <summary>Everything needed to resume a run; saved after every step (20/04 §1).</summary>
public sealed class RunCheckpoint
{
    public required string RunId { get; init; }

    public required string ThreadId { get; init; }

    public required string Agent { get; init; }

    public string? UserId { get; init; }

    public RunStatus Status { get; set; }

    public int Step { get; set; }

    public long Seq { get; set; }

    public long InputTokens { get; set; }

    public long OutputTokens { get; set; }

    public List<ChatMessage> Messages { get; init; } = [];

    public List<ClientToolSpec> ClientTools { get; init; } = [];

    public List<PendingCall> Pending { get; init; } = [];

    public List<FunctionResultContent> CompletedResults { get; init; } = [];
}
