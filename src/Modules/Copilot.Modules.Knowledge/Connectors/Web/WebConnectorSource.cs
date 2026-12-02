using System.Net;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;

namespace Copilot.Modules.Knowledge.Connectors.Web;

public sealed class WebConnectorSource : IConnectorSource
{
    private const int SitemapMaxBytes = 10 * 1024 * 1024;
    private const int MaxChildSitemaps = 50;
    private const string EtagPrefix = "etag:";
    private const string ModifiedPrefix = "lm:";

    public string Kind => ConnectorKinds.Web;

    public void Validate(IReadOnlyDictionary<string, string> config, bool hasSecret) => WebSettings.Parse(config, hasSecret);

    public IReadOnlyList<Uri> Endpoints(IReadOnlyDictionary<string, string> config) => [WebSettings.Parse(config, false).Url];

    public async IAsyncEnumerable<ConnectorEntry> ScanAsync(ConnectorSession session, ConnectorScan scan, [EnumeratorCancellation] CancellationToken ct)
    {
        var settings = WebSettings.Parse(session.Config, false);
        var pages = await PagesAsync(settings, session, ct);
        if (pages.Truncated)
            scan.Truncated = true;
        foreach (var page in pages.Pages)
        {
            ct.ThrowIfCancellationRequested();
            var id = WebAddress.ExternalId(page);
            session.Versions.TryGetValue(id, out var known);
            using var request = new HttpRequestMessage(HttpMethod.Get, page);
            Conditional(request.Headers, known);
            using var response = await session.Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (await EntryAsync(response, id, WebAddress.Slug(page), known, session, ct) is { } entry)
                yield return entry;
        }
    }

    private static async Task<ConnectorEntry?> EntryAsync(HttpResponseMessage response, string id, string slug, string? known, ConnectorSession session,
        CancellationToken ct)
    {
        if (response.StatusCode == HttpStatusCode.NotModified && known is { Length: > 0 })
            return new ConnectorEntry(id, slug + ".txt", known, NotModifiedAsync);
        if (!response.IsSuccessStatusCode)
        {
            var status = (int)response.StatusCode;
            return new ConnectorEntry(id, slug + ".txt", $"error:{status}",
                _ => Task.FromException<byte[]>(new InvalidOperationException($"KNOWLEDGE_CONNECTOR_SOURCE: {status}")));
        }
        var type = response.Content.Headers.ContentType;
        var content = WebContentTypes.Classify(type);
        if (content == WebContent.Unsupported || !WebContentTypes.Allowed(content, session.Extensions))
            return null;
        var charset = type?.CharSet;
        var name = slug + WebContentTypes.Extension(content);
        var limit = session.Limits.MaxFileBytes;
        if (Validator(response) is { } version)
            return new ConnectorEntry(id, name, version, c => ReadAsync(response, content, charset, limit, c));
        var body = await TryReadAsync(response, limit, ct);
        return body is null
            ? new ConnectorEntry(id, name, "oversize", _ => Task.FromException<byte[]>(LimitExceeded(limit)))
            : new ConnectorEntry(id, name, "sha256:" + Convert.ToHexStringLower(SHA256.HashData(body)),
                _ => Task.FromResult(WebContentTypes.Convert(content, body, charset)));
    }

    private static async Task<SitemapPages> PagesAsync(WebSettings settings, ConnectorSession session, CancellationToken ct)
    {
        var origin = settings.Url;
        var maxPages = session.Limits.MaxPages > 0 ? Math.Min(settings.MaxPages, session.Limits.MaxPages) : settings.MaxPages;
        var pages = new SitemapPages(origin, settings.Sitemap ? maxPages : 1);
        if (!settings.Sitemap)
        {
            pages.Take(new SitemapDocument(false, [origin.AbsoluteUri], false));
            return pages;
        }
        var maxListed = session.Limits.MaxListed > 0 ? session.Limits.MaxListed : int.MaxValue;
        var root = await SitemapAsync(session.Http, origin, maxListed, ct);
        if (!root.IsIndex)
        {
            pages.Take(root);
            return pages;
        }
        if (root.Truncated)
            pages.MarkTruncated();
        await ChildrenAsync(root, pages, origin, maxListed, session.Http, ct);
        return pages;
    }

    private static async Task ChildrenAsync(SitemapDocument index, SitemapPages pages, Uri origin, int maxListed, HttpClient http, CancellationToken ct)
    {
        var children = new HashSet<string>(StringComparer.Ordinal);
        foreach (var loc in index.Locations)
        {
            if (WebAddress.Page(loc, origin) is not { } child || !children.Add(WebAddress.ExternalId(child)))
                continue;
            if (children.Count > MaxChildSitemaps)
            {
                pages.MarkTruncated();
                return;
            }
            var document = await SitemapAsync(http, new Uri(WebAddress.ExternalId(child)), maxListed, ct);
            if (!document.IsIndex && !pages.Take(document))
                return;
        }
    }

    private static async Task<SitemapDocument> SitemapAsync(HttpClient http, Uri url, int maxListed, CancellationToken ct)
    {
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"KNOWLEDGE_CONNECTOR_SOURCE: sitemap {WebAddress.ExternalId(url)} returned {(int)response.StatusCode}");
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        var xml = await ConnectorIo.ReadAllAsync(stream, SitemapMaxBytes, ct);
        return SitemapReader.Parse(xml, maxListed);
    }

    private static void Conditional(HttpRequestHeaders headers, string? known)
    {
        if (known is null)
            return;
        if (known.StartsWith(EtagPrefix, StringComparison.Ordinal) && known.Length > EtagPrefix.Length)
            headers.TryAddWithoutValidation("If-None-Match", known[EtagPrefix.Length..]);
        else if (known.StartsWith(ModifiedPrefix, StringComparison.Ordinal) && known.Length > ModifiedPrefix.Length)
            headers.TryAddWithoutValidation("If-Modified-Since", known[ModifiedPrefix.Length..]);
    }

    private static string? Validator(HttpResponseMessage response)
    {
        if (response.Headers.ETag is { } etag)
            return EtagPrefix + etag;
        if (response.Content.Headers.LastModified is { } modified)
            return ModifiedPrefix + modified.ToUniversalTime().ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        return null;
    }

    private static async Task<byte[]> ReadAsync(HttpResponseMessage response, WebContent content, string? charset, int limit, CancellationToken ct)
    {
        if (response.Content.Headers.ContentLength > limit)
            throw LimitExceeded(limit);
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        var body = await ConnectorIo.ReadAllAsync(stream, limit, ct);
        return WebContentTypes.Convert(content, body, charset);
    }

    private static async Task<byte[]?> TryReadAsync(HttpResponseMessage response, int limit, CancellationToken ct)
    {
        if (response.Content.Headers.ContentLength > limit)
            return null;
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        try
        {
            return await ConnectorIo.ReadAllAsync(stream, limit, ct);
        }
        catch (InvalidOperationException e) when (e.Message.StartsWith("KNOWLEDGE_CONNECTOR_LIMIT", StringComparison.Ordinal))
        {
            return null;
        }
    }

    private static Task<byte[]> NotModifiedAsync(CancellationToken ct) =>
        Task.FromException<byte[]>(new InvalidOperationException("KNOWLEDGE_CONNECTOR_SOURCE: the page was not modified; keep the stored version"));

    private static InvalidOperationException LimitExceeded(int limit) => new($"KNOWLEDGE_CONNECTOR_LIMIT: more than {limit} bytes");
}
