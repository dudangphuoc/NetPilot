using System.Text.Json.Nodes;

namespace Copilot.Harness;

/// <summary>Resolved agent manifest: prompt template + variables, tool keys (glob "x.*" allowed), limits.</summary>
public sealed record AgentDefinition(string Key, int Version, string Name, string InstructionsTemplate, JsonObject Variables,
    IReadOnlyList<string> Tools, bool AllowClientTools, AgentLimits Limits);
