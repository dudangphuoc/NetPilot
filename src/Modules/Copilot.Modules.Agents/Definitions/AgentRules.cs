using System.Text.Json;
using System.Text.RegularExpressions;
using Copilot.Harness;
using Copilot.Modules.Identity;

namespace Copilot.Modules.Agents.Definitions;

/// <summary>Manifest rules: slug key, tool patterns (ticket_update, ticket_*, github__*), template syntax,
/// limits, tier.</summary>
public static partial class AgentRules
{
    public static readonly string[] Tiers = ["cheap", "standard", "reasoning"];

    public static void Require(string key, string name, string description, AgentSpec spec) => IdentityRules.Require(
        ("key", IdentityRules.IsSlug(key), "lowercase slug a-z0-9-, 1–64"),
        ("name", IdentityRules.IsName(name), "1–80 characters"),
        ("description", description.Length <= 500, "at most 500 characters"),
        ("instructions", spec.Instructions.Trim().Length is >= 1 and <= 20_000, "1–20 000 characters"),
        ("instructions", spec.Instructions.Length > 20_000 || TemplateRenderer.CheckSyntax(spec.Instructions) is null, "template: " + TemplateRenderer.CheckSyntax(spec.Instructions)),
        ("tools", spec.Tools.Length <= 64 && spec.Tools.All(t => ToolPattern().IsMatch(t)), "up to 64 patterns like ticket_update, ticket_*, github__*"),
        ("max_steps", spec.MaxSteps is >= 1 and <= 64, "1–64"),
        ("tool_timeout_seconds", spec.ToolTimeoutSeconds is >= 1 and <= 600, "1–600"),
        ("tier", Tiers.Contains(spec.Tier), string.Join("|", Tiers)),
        ("variables", spec.Variables is null || spec.Variables.ToJsonString().Length <= 16_000, "at most 16 000 characters of JSON"));

    public static void RequireTemplate(string key, string body) => IdentityRules.Require(
        ("key", IdentityRules.IsSlug(key), "lowercase slug a-z0-9-, 1–64"),
        ("body", body.Length is >= 1 and <= 20_000, "1–20 000 characters"),
        ("body", body.Length > 20_000 || TemplateRenderer.CheckSyntax(body) is null, "template: " + TemplateRenderer.CheckSyntax(body)));

    public static string Serialize(AgentSpec spec) => JsonSerializer.Serialize(spec, AgentsJson.Default.AgentSpec);

    public static AgentSpec Deserialize(string json) => JsonSerializer.Deserialize(json, AgentsJson.Default.AgentSpec)
        ?? throw new InvalidOperationException("Empty agent spec");

    [GeneratedRegex(@"^(\*|[a-zA-Z0-9_-]{1,64}\*?)$")]
    private static partial Regex ToolPattern();
}
