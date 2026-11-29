using System.Text.Json.Nodes;

namespace Copilot.Harness;

public sealed record AgentDefinition(string Key, int Version, string Name, string InstructionsTemplate, JsonObject Variables,
    IReadOnlyList<string> Tools, bool AllowClientTools, AgentLimits Limits, string Tier = "standard", IReadOnlyDictionary<string, string>? Partials = null,
    bool Dynamic = false, IReadOnlyDictionary<string, int>? PartialVersions = null);
