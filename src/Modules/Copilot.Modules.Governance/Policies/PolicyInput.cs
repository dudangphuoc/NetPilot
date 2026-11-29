namespace Copilot.Modules.Governance.Policies;

public sealed record PolicyInput(string Tool, bool SideEffect, string Agent, IReadOnlyDictionary<string, string> Arguments);
