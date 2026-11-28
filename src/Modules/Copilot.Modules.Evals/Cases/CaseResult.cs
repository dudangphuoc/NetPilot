namespace Copilot.Modules.Evals.Cases;

/// <summary>Outcome of one case in a suite run; Decision (C-50): ok | missed | wrong | extra | none (no tool rule).
/// Arguments: "tool {json}" per call.</summary>
public sealed record CaseResult(Guid CaseId, string Name, bool Passed, string[] Failures, string Answer, string[] ToolsCalled, long DurationMs,
    int Repeat = 1, string Decision = "none", int Steps = 0, int ToolErrors = 0, string[]? Arguments = null);
