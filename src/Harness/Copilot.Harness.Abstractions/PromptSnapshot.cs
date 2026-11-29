namespace Copilot.Harness;

public sealed record PromptSnapshot(string Agent, int AgentVersion, string Template, IReadOnlyList<TemplateUse> Partials);
