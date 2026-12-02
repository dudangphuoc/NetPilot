namespace Copilot.Harness;

public sealed record RunContextRequest(ProviderScope Scope, string Question, IReadOnlyList<string> ToolNames, IReadOnlyCollection<string> Attached);
