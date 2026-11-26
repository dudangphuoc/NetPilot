namespace Copilot.Modules.Evals.Cases;

/// <summary>Outcome of one case in a suite run.</summary>
public sealed record CaseResult(Guid CaseId, string Name, bool Passed, string[] Failures, string Answer, string[] ToolsCalled, long DurationMs);
