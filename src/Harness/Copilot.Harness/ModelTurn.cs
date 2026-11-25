using Microsoft.Extensions.AI;

namespace Copilot.Harness;

/// <summary>Collects one streamed model response: updates, resulting tool calls, or the provider error.</summary>
public sealed class ModelTurn
{
    public List<ChatResponseUpdate> Updates { get; } = [];

    public List<FunctionCallContent> Calls { get; } = [];

    public string? Error { get; set; }

    public string? ErrorCode { get; set; }
}
