using Microsoft.Extensions.AI;

namespace Copilot.Harness;

/// <summary>Collects one streamed model response: updates, resulting tool calls, or the provider error.</summary>
public sealed class ModelTurn
{
    public List<ChatResponseUpdate> Updates { get; } = [];

    public List<FunctionCallContent> Calls { get; } = [];

    public string? Error { get; set; }

    public string? ErrorCode { get; set; }

    /// <summary>Hold the answer text instead of streaming it (C-51): a required tool may still be missing and the step
    /// retried, and an answer that is thrown away must not reach the user.</summary>
    public bool Hold { get; init; }

    public List<TextDelta> Held { get; } = [];
}
