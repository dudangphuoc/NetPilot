using System.Text.RegularExpressions;
using Copilot.Cqrs;

namespace Copilot.Modules.Knowledge.Connectors.Git;

public sealed partial record GitConfig(string Provider, string BaseUrl, string Repo, string Branch, string Path)
{
    public const string GitHub = "github";
    public const string GitLab = "gitlab";
    public const string Gitea = "gitea";

    private static readonly HashSet<string> Keys = ["provider", "base_url", "repo", "branch", "path", "extensions"];
    private static readonly HashSet<string> AllowedExtensions = [".md", ".txt", ".csv", ".json", ".html", ".pdf", ".docx", ".xlsx", ".pptx"];

    public static GitConfig Parse(IReadOnlyDictionary<string, string> config)
    {
        foreach (var key in config.Keys)
            if (!Keys.Contains(key)) throw Invalid($"config: unknown key {key}");
        var provider = Value(config, "provider");
        if (provider is not (GitHub or GitLab or Gitea)) throw Invalid("provider: github | gitlab | gitea");
        Extensions(Value(config, "extensions"));
        return new GitConfig(provider, BaseUrlOf(provider, Value(config, "base_url")), RepoOf(provider, Value(config, "repo")),
            BranchOf(Value(config, "branch")), PathOf(Value(config, "path")));
    }

    public IReadOnlyList<string> RepoSegments => Repo.Split('/');

    private static string Value(IReadOnlyDictionary<string, string> config, string key) =>
        config.TryGetValue(key, out var value) ? value.Trim() : "";

    private static void Extensions(string value)
    {
        foreach (var item in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            if (!AllowedExtensions.Contains(item.ToLowerInvariant()))
                throw Invalid("extensions: comma-separated subset of .md,.txt,.csv,.json,.html,.pdf,.docx,.xlsx,.pptx");
    }

    private static string BaseUrlOf(string provider, string value)
    {
        if (value.Length == 0)
            value = provider switch { GitHub => "https://api.github.com", GitLab => "https://gitlab.com", _ => "" };
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || uri.UserInfo.Length > 0
            || uri.Query.Length > 0 || uri.Fragment.Length > 0)
            throw Invalid("base_url: an http(s) URL without credentials, query or fragment (required for gitea)");
        return value.TrimEnd('/');
    }

    private static string RepoOf(string provider, string value)
    {
        var segments = value.Split('/');
        var countOk = provider == GitLab ? segments.Length is >= 2 and <= 20 : segments.Length == 2;
        if (!countOk || value.Length > 255 || segments.Any(s => !RepoSegment().IsMatch(s) || s is "." or ".."))
            throw Invalid(provider == GitLab ? "repo: group/name (nested groups allowed)" : "repo: owner/name");
        return value;
    }

    private static string BranchOf(string value)
    {
        if (value.Length == 0) return "main";
        if (value.Length > 255 || !BranchName().IsMatch(value) || value.Contains("..", StringComparison.Ordinal) || value.Contains("//", StringComparison.Ordinal)
            || value.StartsWith('/') || value.StartsWith('-') || value.EndsWith('/') || value.EndsWith(".lock", StringComparison.Ordinal))
            throw Invalid("branch: a branch name of letters, digits, . _ - /");
        return value;
    }

    private static string PathOf(string value)
    {
        var trimmed = value.Trim('/');
        if (trimmed.Length == 0) return "";
        if (trimmed.Length > 1024 || trimmed.Split('/').Any(s => s.Length == 0 || s is "." or ".." || s.Any(c => c == '\\' || char.IsControl(c))))
            throw Invalid("path: a folder inside the repository, without .. or backslashes");
        return trimmed;
    }

    private static InvalidArgumentException Invalid(string message) => new("VALIDATION_FAILED", message);

    [GeneratedRegex("^[A-Za-z0-9_.-]{1,100}$")]
    private static partial Regex RepoSegment();

    [GeneratedRegex("^[A-Za-z0-9_./-]+$")]
    private static partial Regex BranchName();
}
