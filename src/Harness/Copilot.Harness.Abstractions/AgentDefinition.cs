using System.Text.Json.Nodes;

namespace Copilot.Harness;

/// <summary>Resolved agent manifest: prompt template + variables, tool patterns ("x_*" glob), limits, model tier, the
/// workspace's prompt partials ({{> key}}); Dynamic = an expert that loads plugins/tools at run time (C-28).</summary>
public sealed record AgentDefinition(string Key, int Version, string Name, string InstructionsTemplate, JsonObject Variables,
    IReadOnlyList<string> Tools, bool AllowClientTools, AgentLimits Limits, string Tier = "standard", IReadOnlyDictionary<string, string>? Partials = null,
    bool Dynamic = false, IReadOnlyDictionary<string, int>? PartialVersions = null);
