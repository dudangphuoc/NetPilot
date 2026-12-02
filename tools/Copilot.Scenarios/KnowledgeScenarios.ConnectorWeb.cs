using System.Net;
using System.Text;
using Copilot.Cqrs;
using Copilot.Modules.Knowledge.Connectors;

namespace Copilot.Scenarios;

public static partial class KnowledgeScenarios
{
    private static readonly HashSet<string> WebExtensions = [".md", ".txt", ".csv", ".json", ".html", ".pdf", ".docx", ".xlsx", ".pptx"];

    private static IEnumerable<Scenario> WebConnectorScenarios(RunsFixture f)
    {
        yield return new("knowledge_connector_web_sitemap", () => WebSitemap(f));
        yield return new("knowledge_connector_web_page_and_limits", () => WebPageAndLimits(f));
    }

    private static IConnectorSource WebSource(RunsFixture f) =>
        f.Get<IEnumerable<IConnectorSource>>().Single(s => s.Kind == ConnectorKinds.Web);

    private static async Task<string?> WebSitemap(RunsFixture f)
    {
        var source = WebSource(f);
        await using var server = new FakeHttpServer().Start();
        var origin = server.BaseUri;
        server.Handler = request => SitemapSite(origin, request);
        var config = new Dictionary<string, string> { ["url"] = origin + "sitemap_index.xml", ["mode"] = "sitemap", ["max_pages"] = "2" };
        source.Validate(config, false);
        if (source.Endpoints(config) is not [var endpoint] || endpoint != new Uri(origin + "sitemap_index.xml"))
            return "endpoints should be the configured url";
        using var http = WebHttp();
        var scan = new ConnectorScan();
        var first = await WebScanAsync(source, WebSession(f, config, http, new Dictionary<string, string>()), scan);
        if (first.Count != 2 || !scan.Truncated)
            return $"expected 2 entries and truncated, got {first.Count} truncated={scan.Truncated}";
        if (first[0].Id != origin + "docs/Guide.html" || first[1].Id != origin + "docs/guide.html")
            return "unexpected external ids: " + string.Join(", ", first.Select(e => e.Id));
        if (first[0].Name != "docs-guide-html.txt" || first[0].Version != "etag:\"v-docs-Guide.html\"")
            return $"unexpected name/version {first[0].Name} {first[0].Version}";
        if (WebHtmlProblem(first[0].Text) is { } problem)
            return problem;
        if (first[1].Error != "KNOWLEDGE_CONNECTOR_SOURCE: 404")
            return "404 page should yield an entry that fails to read, got " + first[1].Error;
        var requests = server.Requests.ToArray();
        if (requests.Any(r => r.Contains("faq") || r.Contains("contact") || r.Contains("other.invalid") || r.Contains("img")))
            return "fetched beyond max_pages or another host: " + string.Join(", ", requests);
        return await WebRescanProblemAsync(f, source, server, config, http, first);
    }

    private static FakeResponse SitemapSite(Uri origin, System.Net.HttpListenerRequest request)
    {
        var path = request.Url!.AbsolutePath;
        if (path == "/sitemap_index.xml")
            return Xml($"""
                <?xml version="1.0" encoding="UTF-8"?>
                <sitemapindex xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">
                  <sitemap><loc>{origin}sitemap-pages.xml</loc></sitemap>
                  <sitemap><loc>http://other.invalid/sitemap.xml</loc></sitemap>
                </sitemapindex>
                """);
        if (path == "/sitemap-pages.xml")
            return Xml($"""
                <?xml version="1.0" encoding="UTF-8"?>
                <urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9" xmlns:image="http://www.google.com/schemas/sitemap-image/1.1">
                  <url><loc>http://other.invalid/elsewhere</loc></url>
                  <url><loc>{origin}docs/Guide.html#top</loc><image:loc>{origin}img/a.png</image:loc></url>
                  <url><loc>{origin}docs/guide.html</loc></url>
                  <url><loc>{origin}faq</loc></url>
                  <url><loc>{origin}contact</loc></url>
                </urlset>
                """);
        if (path is not ("/docs/Guide.html" or "/faq" or "/contact"))
            return new FakeResponse(404, [], "text/plain");
        var etag = $"\"v-{path.Trim('/').Replace('/', '-')}\"";
        var headers = new Dictionary<string, string> { ["ETag"] = etag };
        if (request.Headers["If-None-Match"] == etag)
            return new FakeResponse(304, [], "text/html", headers);
        return new FakeResponse(200, Encoding.UTF8.GetBytes($"""
            <!DOCTYPE html><html><head><title>Page {path}</title><style>body {"{"} color: red {"}"}</style>
            <script>secret()</script><SCRIPT type="text/javascript">alsoSecret()</SCRIPT></head>
            <body><!-- hidden comment --><h1>Nghỉ phép &amp; chế độ</h1><p>Line   one<br>Line two</p>


            <noscript>enable js</noscript><ul><li>Item A</li><li>Item B</li></ul></body></html>
            """), "text/html; charset=utf-8", headers);
    }

    private static string? WebHtmlProblem(string text)
    {
        if (text.Contains("secret()") || text.Contains("alsoSecret") || text.Contains("color: red") || text.Contains("enable js") || text.Contains("hidden comment") || text.Contains('<'))
            return "html leaked script, style, noscript, comment or tags: " + text;
        if (!text.Contains("Nghỉ phép & chế độ") || !text.Contains("Line one\nLine two") || !text.Contains("Item A") || !text.Contains("Item B") || text.Contains("\n\n\n") || text.Contains("  "))
            return "html text is not normalised: " + text;
        return null;
    }

    private static async Task<string?> WebRescanProblemAsync(RunsFixture f, IConnectorSource source, FakeHttpServer server, Dictionary<string, string> config, HttpClient http,
        List<(string Id, string Name, string Version, string Text, string Error)> first)
    {
        var versions = first.Where(e => e.Error.Length == 0).ToDictionary(e => e.Id, e => e.Version);
        lock (server.Headers)
            server.Headers.Clear();
        var again = await WebScanAsync(source, WebSession(f, config, http, versions), new ConnectorScan(), read: false);
        if (again.Count != 2 || again[0].Version != first[0].Version)
            return "rescan should keep the stored version on 304";
        bool sentConditional;
        lock (server.Headers)
            sentConditional = server.Headers.Any(h => h["If-None-Match"] == "\"v-docs-Guide.html\"");
        if (!sentConditional)
            return "rescan did not send If-None-Match";
        var reread = await WebScanAsync(source, WebSession(f, config, http, versions), new ConnectorScan());
        return reread[0].Error.StartsWith("KNOWLEDGE_CONNECTOR_SOURCE", StringComparison.Ordinal) ? null : "reading a 304 entry should fail";
    }

    private const string WebLastModified = "Tue, 01 Dec 2026 10:00:00 GMT";

    private static async Task<string?> WebPageAndLimits(RunsFixture f)
    {
        var source = WebSource(f);
        await using var server = new FakeHttpServer().Start();
        var origin = server.BaseUri;
        server.Handler = request => LimitsSite(origin, request);
        using var http = WebHttp();
        return WebValidateProblem(source, origin)
            ?? await WebPageProblemAsync(f, source, origin, http)
            ?? await WebSitemapRejectProblemAsync(f, source, server, http);
    }

    private static FakeResponse LimitsSite(Uri origin, System.Net.HttpListenerRequest request) => request.Url!.AbsolutePath switch
    {
        "/logo" => new FakeResponse(200, new byte[64], "image/png", new Dictionary<string, string> { ["ETag"] = "\"png\"" }),
        "/big" => new FakeResponse(200, Encoding.UTF8.GetBytes("<p>" + new string('x', 4096) + "</p>"), "text/html", new Dictionary<string, string> { ["ETag"] = "\"big\"" }),
        "/big-plain" => new FakeResponse(200, Encoding.UTF8.GetBytes(new string('y', 4096)), "text/plain"),
        "/notes" => request.Headers["If-Modified-Since"] == WebLastModified
            ? new FakeResponse(304, [], "text/markdown")
            : new FakeResponse(200, "# Notes\n"u8.ToArray(), "text/markdown; charset=utf-8", new Dictionary<string, string> { ["Last-Modified"] = WebLastModified }),
        "/plain" => new FakeResponse(200, "plain body"u8.ToArray(), "text/plain"),
        "/billion.xml" => Xml("""
            <?xml version="1.0"?>
            <!DOCTYPE lolz [<!ENTITY lol "lol"><!ENTITY lol2 "&lol;&lol;&lol;&lol;&lol;&lol;&lol;&lol;&lol;&lol;"><!ENTITY lol3 "&lol2;&lol2;&lol2;&lol2;&lol2;&lol2;&lol2;&lol2;&lol2;&lol2;">]>
            <urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"><url><loc>&lol3;</loc></url></urlset>
            """),
        "/xxe.xml" => Xml($"""
            <?xml version="1.0"?>
            <!DOCTYPE urlset [<!ENTITY xxe SYSTEM "{origin}plain">]>
            <urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"><url><loc>{origin}&xxe;</loc></url></urlset>
            """),
        "/notasitemap.xml" => Xml("<rss><channel/></rss>"),
        _ => new FakeResponse(404, [], "text/plain"),
    };

    private static string? WebValidateProblem(IConnectorSource source, Uri origin)
    {
        foreach (var (bad, secret, why) in new (Dictionary<string, string>, bool, string)[]
                 {
                     (new() { ["url"] = "ftp://example.com/" }, false, "ftp url"),
                     (new() { ["url"] = "https://user:pw@example.com/" }, false, "userinfo"),
                     (new() { ["url"] = origin.ToString(), ["mode"] = "crawl" }, false, "mode"),
                     (new() { ["url"] = origin.ToString(), ["max_pages"] = "0" }, false, "max_pages 0"),
                     (new() { ["url"] = origin.ToString(), ["extensions"] = ".exe" }, false, "extension"),
                     (new() { ["url"] = origin.ToString(), ["depth"] = "2" }, false, "unknown key"),
                     (new(), false, "missing url"),
                     (new() { ["url"] = origin.ToString() }, true, "a secret"),
                 })
        {
            try
            {
                source.Validate(bad, secret);
                return "validate accepted " + why;
            }
            catch (InvalidArgumentException e) when (e.Reason == "VALIDATION_FAILED") { }
        }
        return null;
    }

    private static async Task<string?> WebPageProblemAsync(RunsFixture f, IConnectorSource source, Uri origin, HttpClient http)
    {
        var none = new Dictionary<string, string>();
        if ((await WebScanAsync(source, WebSession(f, Page(origin, "logo"), http, none), new ConnectorScan())).Count != 0)
            return "image/png page should not be yielded";
        var big = await WebScanAsync(source, WebSession(f, Page(origin, "big"), http, none), new ConnectorScan());
        if (big is not [{ Version: "etag:\"big\"" } bigEntry] || !bigEntry.Error.StartsWith("KNOWLEDGE_CONNECTOR_LIMIT", StringComparison.Ordinal))
            return "oversized page should fail to read with KNOWLEDGE_CONNECTOR_LIMIT, got " + string.Join(", ", big.Select(e => e.Version + " " + e.Error));
        var bigPlain = await WebScanAsync(source, WebSession(f, Page(origin, "big-plain"), http, none), new ConnectorScan());
        if (bigPlain is not [{ } bigPlainEntry] || !bigPlainEntry.Error.StartsWith("KNOWLEDGE_CONNECTOR_LIMIT", StringComparison.Ordinal))
            return "oversized page without validator should fail with KNOWLEDGE_CONNECTOR_LIMIT";
        var plain = await WebScanAsync(source, WebSession(f, Page(origin, "plain"), http, none), new ConnectorScan());
        if (plain is not [{ Name: "plain.txt", Text: "plain body" } plainEntry]
            || plainEntry.Version != "sha256:" + Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData("plain body"u8)))
            return "text/plain without validators should use a sha256 version";
        var notes = await WebScanAsync(source, WebSession(f, Page(origin, "notes"), http, none), new ConnectorScan());
        if (notes is not [{ Name: "notes.md", Text: "# Notes\n" } noteEntry] || noteEntry.Version != "lm:" + WebLastModified)
            return "markdown page should use the Last-Modified version, got " + string.Join(", ", notes.Select(e => e.Name + " " + e.Version));
        var notesAgain = await WebScanAsync(source, WebSession(f, Page(origin, "notes"), http, new Dictionary<string, string> { [noteEntry.Id] = noteEntry.Version }),
            new ConnectorScan(), read: false);
        if (notesAgain is not [{ } notModified] || notModified.Version != noteEntry.Version)
            return "If-Modified-Since should yield the stored version on 304";
        var filtered = await WebScanAsync(source, WebSession(f, Page(origin, "plain"), http, none, new HashSet<string> { ".pdf" }), new ConnectorScan());
        return filtered.Count == 0 ? null : "extensions filter should drop a text page";
    }

    private static async Task<string?> WebSitemapRejectProblemAsync(RunsFixture f, IConnectorSource source, FakeHttpServer server, HttpClient http)
    {
        foreach (var sitemap in new[] { "billion.xml", "xxe.xml", "notasitemap.xml", "missing.xml" })
        {
            var before = server.Requests.Count;
            var yielded = 0;
            try
            {
                var config = new Dictionary<string, string> { ["url"] = server.BaseUri + sitemap, ["mode"] = "sitemap" };
                await foreach (var _ in source.ScanAsync(WebSession(f, config, http, new Dictionary<string, string>()), new ConnectorScan(), CancellationToken.None))
                    yielded++;
                return $"{sitemap} should be rejected";
            }
            catch (InvalidOperationException e) when (e.Message.StartsWith("KNOWLEDGE_CONNECTOR_SOURCE", StringComparison.Ordinal))
            {
                if (yielded != 0 || server.Requests.Count != before + 1)
                    return $"{sitemap} yielded {yielded} entries or fetched {server.Requests.Count - before} urls";
            }
        }
        return null;
    }

    private static Dictionary<string, string> Page(Uri origin, string path) => new() { ["url"] = origin + path };

    private static FakeResponse Xml(string xml) => new(200, Encoding.UTF8.GetBytes(xml), "application/xml");

    private static HttpClient WebHttp() => new(new SocketsHttpHandler
    {
        UseProxy = false,
        AllowAutoRedirect = true,
        MaxAutomaticRedirections = 5,
        AutomaticDecompression = DecompressionMethods.None,
    }) { Timeout = TimeSpan.FromSeconds(30) };

    private static ConnectorSession WebSession(RunsFixture f, Dictionary<string, string> config, HttpClient http, Dictionary<string, string> versions,
        IReadOnlySet<string>? extensions = null) =>
        new(Guid.CreateVersion7(), f.Workspace, config, "", "", versions, extensions ?? WebExtensions, http,
            new ConnectorLimits(50000, 1024, 100L << 20, 1L << 30, 20000, 500));

    private static async Task<List<(string Id, string Name, string Version, string Text, string Error)>> WebScanAsync(IConnectorSource source, ConnectorSession session, ConnectorScan scan, bool read = true)
    {
        var entries = new List<(string Id, string Name, string Version, string Text, string Error)>();
        await foreach (var entry in source.ScanAsync(session, scan, CancellationToken.None))
        {
            var text = "";
            var error = "";
            if (read)
            {
                try { text = Encoding.UTF8.GetString(await entry.ReadAsync(CancellationToken.None)); }
                catch (InvalidOperationException e) { error = e.Message; }
            }
            entries.Add((entry.ExternalId, entry.Name, entry.Version, text, error));
        }
        return entries;
    }
}
