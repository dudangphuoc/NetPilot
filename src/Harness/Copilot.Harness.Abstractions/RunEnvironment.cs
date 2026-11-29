namespace Copilot.Harness;

public sealed record RunEnvironment(string Name, IReadOnlyDictionary<string, int> Agents, IReadOnlyDictionary<string, int> Templates, int? PolicyVersion,
    int? MaxSteps, int? ToolTimeoutSeconds, long? DailyTokenBudget, IReadOnlyDictionary<string, string> TierModels, IReadOnlyDictionary<string, string> Flags)
{
    public const string Dev = "dev";
    public const string Prod = "prod";

    public static RunEnvironment Default(string name) => new(name, new Dictionary<string, int>(), new Dictionary<string, int>(), null, null, null, null,
        new Dictionary<string, string>(), new Dictionary<string, string>());

    public static bool IsKnown(string name) => name is Dev or Prod;

    public string Pin(string agentRef) => !agentRef.Contains('@') && Agents.TryGetValue(agentRef, out var v) ? $"{agentRef}@{v}" : agentRef;

    public AgentDefinition Apply(AgentDefinition agent) => MaxSteps is null && ToolTimeoutSeconds is null ? agent : agent with
    {
        Limits = agent.Limits with { MaxSteps = MaxSteps ?? agent.Limits.MaxSteps, ToolTimeoutSeconds = ToolTimeoutSeconds ?? agent.Limits.ToolTimeoutSeconds },
    };
}
