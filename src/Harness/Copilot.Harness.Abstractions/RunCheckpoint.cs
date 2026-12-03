using Microsoft.Extensions.AI;

namespace Copilot.Harness;

public sealed class RunCheckpoint
{
    public required string RunId { get; init; }

    public required string ThreadId { get; init; }

    public required string Agent { get; init; }

    public string? UserId { get; init; }

    public string? WorkspaceId { get; init; }

    public string? Model { get; set; }

    public Guid? ConnectionId { get; init; }

    public string Environment { get; init; } = RunEnvironment.Prod;

    public int AgentVersion { get; set; }

    public string? ExternalState { get; set; }

    public RunStatus Status { get; set; }

    public int Step { get; set; }

    public long Seq { get; set; }

    public long InputTokens { get; set; }

    public long OutputTokens { get; set; }

    public long CostMicros { get; set; }

    public List<ChatMessage> Messages { get; init; } = [];

    public List<ClientToolSpec> ClientTools { get; init; } = [];

    public List<string> LoadedTools { get; init; } = [];

    public List<string> RoutedPlugins { get; init; } = [];

    public List<string> AttachedContexts { get; init; } = [];

    public bool ToolChecked { get; set; }

    public Dictionary<string, string> Profile { get; init; } = [];

    public PromptSnapshot? Prompt { get; set; }

    public List<PendingCall> Pending { get; init; } = [];

    public List<FunctionResultContent> CompletedResults { get; init; } = [];
}
