namespace Copilot.Modules.Agents.Environments;

public sealed record EnvironmentSettings(Dictionary<string, int>? Agents = null, Dictionary<string, int>? Templates = null, int? PolicyVersion = null,
    int? MaxSteps = null, int? ToolTimeoutSeconds = null, long? DailyTokenBudget = null, Dictionary<string, string>? TierModels = null,
    Dictionary<string, string>? Flags = null);
