using System.Text.Json.Nodes;

namespace Copilot.Harness;

/// <summary>Resolved agent manifest: prompt template + variables, tool patterns ("x_*" glob), limits, model tier and
/// the workspace's prompt partials ({{> key}}).</summary>
public sealed record AgentDefinition(string Key, int Version, string Name, string InstructionsTemplate, JsonObject Variables,
    IReadOnlyList<string> Tools, bool AllowClientTools, AgentLimits Limits, string Tier = "standard", IReadOnlyDictionary<string, string>? Partials = null);
