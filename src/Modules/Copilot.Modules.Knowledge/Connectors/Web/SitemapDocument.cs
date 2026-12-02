namespace Copilot.Modules.Knowledge.Connectors.Web;

public sealed record SitemapDocument(bool IsIndex, IReadOnlyList<string> Locations, bool Truncated);
