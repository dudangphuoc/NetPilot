using Copilot.Harness;

namespace Copilot.Modules.Runs.Persistence;

/// <summary>A run with what a person reads: thread title, question, environment, model, error (S-02).</summary>
public sealed record RunRow(string Id, Guid? WorkspaceId, Guid? UserId, string ThreadId, string Agent, int AgentVersion, RunStatus Status,
    long InputTokens, long OutputTokens, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, string Environment, string Title, string Question, string Model,
    string Error, long CostMicros);
