using Copilot.Modules.Identity;
using Copilot.Modules.Providers.Persistence;

namespace Copilot.Modules.Providers.Connections;

/// <summary>Input rules for connections and models.</summary>
public static class ProviderRules
{
    public static readonly string[] Tiers = ["cheap", "standard", "reasoning", "decision"];

    public static void RequireConnection(string name, ProviderProtocol protocol, ProviderType type, string endpoint, string apiKey, string model) =>
        IdentityRules.Require(
            ("name", IdentityRules.IsName(name), "1–80 characters"),
            ("endpoint", IsEndpoint(endpoint), "an http(s) URL"),
            ("api_key", apiKey.Length is >= 1 and <= 4096 && !apiKey.Any(char.IsWhiteSpace), "1–4096 characters, no spaces"),
            ("default_model", model.Trim().Length is >= 1 and <= 200, "1–200 characters"),
            ("provider_type", (protocol == ProviderProtocol.Decision) == (type == ProviderType.TypeSafe), "decision ⇔ type_safe"),
            ("provider_type", type != ProviderType.GithubCopilot, "github_copilot is created by connecting GitHub (StartGitHubLogin)"));

    public static void RequireKey(string apiKey) =>
        IdentityRules.Require(("api_key", apiKey.Length is >= 1 and <= 4096 && !apiKey.Any(char.IsWhiteSpace), "1–4096 characters, no spaces"));

    public static void RequireModel(string model, string tier, int? maxStateTokens, int? rpm) =>
        IdentityRules.Require(
            ("model", model.Trim().Length is >= 1 and <= 200, "1–200 characters"),
            ("tier", Tiers.Contains(tier), string.Join("|", Tiers)),
            ("max_state_tokens", maxStateTokens is null or (>= 1 and <= 1_000_000), "1–1 000 000"),
            ("rpm_limit", rpm is null or (>= 1 and <= 100_000), "1–100 000"));

    public static string Hint(string apiKey) => apiKey.Length >= 8 ? "…" + apiKey[^4..] : "…";

    private static bool IsEndpoint(string value) => Uri.TryCreate(value, UriKind.Absolute, out var u) && u.Scheme is "https" or "http" && u.Query.Length == 0;
}
