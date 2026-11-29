using Microsoft.Extensions.AI;

namespace Copilot.Harness;

public sealed class ModelTurn
{
    public List<ChatResponseUpdate> Updates { get; } = [];

    public List<FunctionCallContent> Calls { get; } = [];

    public string? Error { get; set; }

    public string? ErrorCode { get; set; }

    public bool Hold { get; init; }

    public List<TextDelta> Held { get; } = [];
}
