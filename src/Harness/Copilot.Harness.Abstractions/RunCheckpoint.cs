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

    /// <summary>Model of this turn (user's pick, else the environment's tier model); resume keeps it.</summary>
    public string? Model { get; set; }

    /// <summary>Environment the run belongs to (dev | prod, C-33): pins, limits and budget.</summary>
    public string Environment { get; init; } = RunEnvironment.Prod;

    /// <summary>Version the run started with; resume uses it so a later publish does not change a running agent.</summary>
    public int AgentVersion { get; set; }

    /// <summary>Engine-specific state, e.g. a serialized MAF AgentSession (C-19).</summary>
    public string? ExternalState { get; set; }

    public RunStatus Status { get; set; }

    public int Step { get; set; }

    public long Seq { get; set; }

    public long InputTokens { get; set; }

    public long OutputTokens { get; set; }

    /// <summary>Cost so far in micro-USD (C-34).</summary>
    public long CostMicros { get; set; }

    public List<ChatMessage> Messages { get; init; } = [];

    public List<ClientToolSpec> ClientTools { get; init; } = [];

    /// <summary>Tool names or patterns a dynamic expert loaded during the run (preload + tool_load), C-28.</summary>
    public List<string> LoadedTools { get; init; } = [];

    /// <summary>Plugins the route picked from the question (C-51); non-empty = a tool is required.</summary>
    public List<string> RoutedPlugins { get; init; } = [];

    /// <summary>The required-tool check already retried once (C-51).</summary>
    public bool ToolChecked { get; set; }

    /// <summary>The run user's profile at start (name, language, instructions…), rendered as {{profile.*}}.</summary>
    public Dictionary<string, string> Profile { get; init; } = [];

    /// <summary>Template and partial versions this run rendered (C-29); resume and replay never re-render.</summary>
    public PromptSnapshot? Prompt { get; set; }

    public List<PendingCall> Pending { get; init; } = [];

    public List<FunctionResultContent> CompletedResults { get; init; } = [];
}
