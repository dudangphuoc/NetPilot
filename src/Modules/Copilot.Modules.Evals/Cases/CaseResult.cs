namespace Copilot.Modules.Evals.Cases;

public sealed record CaseResult(Guid CaseId, string Name, bool Passed, string[] Failures, string Answer, string[] ToolsCalled, long DurationMs,
    int Repeat = 1, string Decision = "none", int Steps = 0, int ToolErrors = 0, string[]? Arguments = null);
