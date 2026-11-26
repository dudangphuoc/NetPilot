using Microsoft.Extensions.Configuration;

namespace Copilot.Modules.Providers.Connectors;

/// <summary>Connectors:GitHub (the instance's GitHub App, C-36) and Connectors:Copilot (the sidecar). The connector is
/// available only when both a client id and a sidecar URL are set.</summary>
public sealed record GitHubOptions(string ClientId, string? ClientSecret, Uri BaseUrl, Uri ApiUrl, Uri? SidecarUrl, string SidecarToken,
    IReadOnlyList<(string Model, string Tier)> Models)
{
    public const string Endpoint = "https://api.githubcopilot.com";

    public bool Available => ClientId.Length > 0 && SidecarUrl is not null;

    public string DefaultModel => Models.Count > 0 ? Models[0].Model : "gpt-5-mini";

    public static GitHubOptions From(IConfiguration configuration)
    {
        var gh = configuration.GetSection("Connectors:GitHub");
        var sidecar = configuration.GetSection("Connectors:Copilot");
        return new(gh["ClientId"] ?? "", gh["ClientSecret"] is { Length: > 0 } s ? s : null,
            new Uri(gh["BaseUrl"] ?? "https://github.com/"), new Uri(gh["ApiUrl"] ?? "https://api.github.com/"),
            sidecar["Url"] is { Length: > 0 } url ? new Uri(url) : null, sidecar["Token"] ?? configuration["Maf:Runner:Token"] ?? "",
            ParseModels(gh["Models"] ?? "gpt-5-mini:standard,gpt-4.1:cheap,claude-sonnet-4.5:reasoning"));
    }

    /// <summary>"model:tier,model:tier"; the first model is the connection's default.</summary>
    public static List<(string, string)> ParseModels(string value) =>
        [.. value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => p.Split(':', 2)).Select(p => (p[0], p.Length > 1 ? p[1] : "standard"))];
}
