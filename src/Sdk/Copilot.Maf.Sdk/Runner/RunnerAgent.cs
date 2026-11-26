namespace Copilot.Maf.Sdk.Runner;

/// <summary>An agent the runner can run: its identity and its factory.</summary>
public sealed record RunnerAgent(string Key, int Version, string Name, IReadOnlyList<string> Tools, Func<MafAgentContext, Microsoft.Agents.AI.AIAgent> Create);
