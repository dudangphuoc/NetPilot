using Copilot.Harness;

namespace Copilot.Modules.Runs.Persistence;

public sealed record RunRow(string Id, Guid? WorkspaceId, Guid? UserId, string ThreadId, string Agent, int AgentVersion, RunStatus Status,
    long InputTokens, long OutputTokens, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, string Environment, string Title, string Question, string Model,
    string Error, long CostMicros);
