using System.Text.Json.Nodes;

namespace Copilot.Modules.Agents.Definitions;

/// <summary>The editable part of an agent manifest (stored as jsonb): prompt template, variables, tool patterns,
/// limits and model tier.</summary>
public sealed record AgentSpec(string Instructions, JsonObject? Variables, string[] Tools, bool AllowClientTools = false, int MaxSteps = 16,
    int ToolTimeoutSeconds = 60, string Tier = "standard");
