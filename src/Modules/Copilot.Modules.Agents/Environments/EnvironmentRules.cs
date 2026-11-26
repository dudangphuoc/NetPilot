using System.Text.Json;
using System.Text.RegularExpressions;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Agents.Persistence;

namespace Copilot.Modules.Agents.Environments;

/// <summary>Validation of environment settings and their effective values (pins, else the latest).</summary>
public static partial class EnvironmentRules
{
    private static readonly string[] Tiers = ["cheap", "standard", "reasoning"];

    public static void RequireName(string name)
    {
        if (!RunEnvironment.IsKnown(name)) throw new InvalidArgumentException("ENV_UNKNOWN", "Environment is dev or prod");
    }

    /// <summary>Pins must exist (published agents, saved templates, policy ≤ latest); limits in range.</summary>
    public static async Task ValidateAsync(IReadSession db, Guid ws, EnvironmentSettings s, int? latestPolicy, CancellationToken ct)
    {
        var errors = new Dictionary<string, string>();
        foreach (var (key, version) in s.Agents ?? [])
            if (await db.GetPublishedAsync(ws, key, version, ct) is null) errors[$"agents.{key}"] = $"{key}@{version} is not a published version";
        var templates = await db.TemplateVersionsAsync(ws, ct);
        foreach (var (key, version) in s.Templates ?? [])
            if (!templates.Any(t => t.Key == key && t.Version == version)) errors[$"templates.{key}"] = $"template {key}@{version} does not exist";
        if (s.PolicyVersion is { } p && (p < 1 || latestPolicy is null || p > latestPolicy)) errors["policy_version"] = "no such policy version";
        if (s.MaxSteps is { } m && m is < 1 or > 64) errors["max_steps"] = "1–64";
        if (s.ToolTimeoutSeconds is { } t && t is < 1 or > 600) errors["tool_timeout_seconds"] = "1–600";
        if (s.DailyTokenBudget is { } b && b < 1_000) errors["daily_token_budget"] = "at least 1000 tokens";
        foreach (var (tier, model) in s.TierModels ?? [])
            if (!Tiers.Contains(tier) || model.Trim().Length is 0 or > 120) errors[$"tier_models.{tier}"] = "tier cheap | standard | reasoning, model 1–120 characters";
        if (s.Flags is { Count: > 50 }) errors["flags"] = "at most 50 flags";
        foreach (var (key, value) in s.Flags ?? [])
            if (!FlagKey().IsMatch(key) || value.Length > 200) errors[$"flags.{key}"] = "key [a-z0-9_.-]{1,40}, value ≤ 200 characters";
        if (errors.Count > 0) throw new ValidationException(errors);
    }

    /// <summary>What an environment's runs use now: each pin, else the latest agent / template / policy.</summary>
    public static EnvironmentSettings Effective(EnvironmentSettings s, List<AgentSummaryRow> agents, List<TemplateChoice> templates, int? latestPolicy) => s with
    {
        Agents = agents.Where(a => a.PublishedVersion is not null)
            .ToDictionary(a => a.Key, a => s.Agents?.GetValueOrDefault(a.Key) is { } v and > 0 ? v : a.PublishedVersion!.Value),
        Templates = templates.ToDictionary(t => t.Key, t => s.Templates?.GetValueOrDefault(t.Key) is { } v and > 0 ? v : t.Versions.Max()),
        PolicyVersion = s.PolicyVersion ?? latestPolicy,
    };

    public static string Serialize(EnvironmentSettings s) => JsonSerializer.Serialize(s, EnvironmentsJson.Default.EnvironmentSettings);

    [GeneratedRegex("^[a-z0-9_.-]{1,40}$")]
    private static partial Regex FlagKey();
}
