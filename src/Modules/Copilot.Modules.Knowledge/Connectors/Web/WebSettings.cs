using Copilot.Cqrs;

namespace Copilot.Modules.Knowledge.Connectors.Web;

public sealed record WebSettings(Uri Url, bool Sitemap, int MaxPages)
{
    public const string PageMode = "page";
    public const string SitemapMode = "sitemap";
    public const int DefaultMaxPages = 100;
    public const int UpperMaxPages = 500;

    private static readonly HashSet<string> Keys = ["url", "mode", "max_pages", "extensions"];
    private static readonly HashSet<string> KnownExtensions = [".md", ".txt", ".csv", ".json", ".html", ".pdf", ".docx", ".xlsx", ".pptx"];

    public static WebSettings Parse(IReadOnlyDictionary<string, string> config, bool hasSecret)
    {
        var unknown = config.Keys.Where(k => !Keys.Contains(k)).Order(StringComparer.Ordinal).ToList();
        if (unknown.Count > 0)
            throw Invalid($"unknown web connector settings: {string.Join(", ", unknown)}");
        if (hasSecret)
            throw Invalid("web connectors take no secret");
        if (!config.TryGetValue("url", out var raw) || string.IsNullOrWhiteSpace(raw))
            throw Invalid("url is required");
        if (!Uri.TryCreate(raw.Trim(), UriKind.Absolute, out var url) || (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps))
            throw Invalid("url: an absolute http or https address");
        if (url.UserInfo.Length > 0)
            throw Invalid("url: user name or password in the address is not allowed");
        var mode = config.TryGetValue("mode", out var m) && m.Length > 0 ? m : PageMode;
        if (mode != PageMode && mode != SitemapMode)
            throw Invalid("mode: page or sitemap");
        var maxPages = DefaultMaxPages;
        if (config.TryGetValue("max_pages", out var mp) && mp.Length > 0
            && (!int.TryParse(mp, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out maxPages) || maxPages < 1 || maxPages > UpperMaxPages))
            throw Invalid($"max_pages: a whole number from 1 to {UpperMaxPages}");
        if (config.TryGetValue("extensions", out var ext) && ext.Length > 0)
        {
            var bad = ext.Split(',', StringSplitOptions.TrimEntries).Where(e => !KnownExtensions.Contains(e.ToLowerInvariant())).ToList();
            if (bad.Count > 0)
                throw Invalid($"extensions: comma-separated subset of {string.Join(",", KnownExtensions)}");
        }
        return new WebSettings(url, mode == SitemapMode, maxPages);
    }

    private static InvalidArgumentException Invalid(string message) => new("VALIDATION_FAILED", message);
}
