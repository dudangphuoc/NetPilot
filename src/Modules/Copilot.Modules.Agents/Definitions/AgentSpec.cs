using System.Text.Json.Nodes;

namespace Copilot.Modules.Agents.Definitions;

public sealed record AgentSpec(string Instructions, JsonObject? Variables, string[] Tools, bool AllowClientTools = false, int MaxSteps = 16,
    int ToolTimeoutSeconds = 60, string Tier = "standard");
