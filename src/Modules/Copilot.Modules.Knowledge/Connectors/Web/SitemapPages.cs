namespace Copilot.Modules.Knowledge.Connectors.Web;

public sealed class SitemapPages(Uri origin, int maxPages)
{
    private readonly HashSet<string> seen = new(StringComparer.Ordinal);
    private readonly List<Uri> pages = [];

    public IReadOnlyList<Uri> Pages => pages;

    public bool Truncated { get; private set; }

    public bool Take(SitemapDocument document)
    {
        if (document.Truncated)
            Truncated = true;
        foreach (var loc in document.Locations)
        {
            if (WebAddress.Page(loc, origin) is not { } page || !seen.Add(WebAddress.ExternalId(page)))
                continue;
            if (pages.Count >= maxPages)
            {
                Truncated = true;
                return false;
            }
            pages.Add(new Uri(WebAddress.ExternalId(page)));
        }
        return true;
    }

    public void MarkTruncated() => Truncated = true;
}
