namespace Copilot.Harness;

/// <summary>What a run's system prompt was rendered from: agent template, each partial's version and body.</summary>
public sealed record PromptSnapshot(string Agent, int AgentVersion, string Template, IReadOnlyList<TemplateUse> Partials);
