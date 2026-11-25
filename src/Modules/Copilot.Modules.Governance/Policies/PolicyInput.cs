namespace Copilot.Modules.Governance.Policies;

/// <summary>What a policy sees of a tool call; Arguments are already in string form.</summary>
public sealed record PolicyInput(string Tool, bool SideEffect, string Agent, IReadOnlyDictionary<string, string> Arguments);
