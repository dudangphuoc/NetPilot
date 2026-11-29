namespace Copilot.Maf.Sdk.Runner;

public sealed record RunnerAgent(string Key, int Version, string Name, IReadOnlyList<string> Tools, Func<MafAgentContext, Microsoft.Agents.AI.AIAgent> Create);
