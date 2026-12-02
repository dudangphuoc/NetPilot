using System.Xml;

namespace Copilot.Modules.Knowledge.Connectors.Web;

public static class SitemapReader
{
    private static readonly XmlReaderSettings Settings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        IgnoreComments = true,
        IgnoreProcessingInstructions = true,
        IgnoreWhitespace = true,
        MaxCharactersFromEntities = 0,
        CloseInput = true,
    };

    public static SitemapDocument Parse(byte[] xml, int maxLocations)
    {
        try
        {
            using var reader = XmlReader.Create(new MemoryStream(xml, writable: false), Settings);
            reader.MoveToContent();
            var isIndex = reader.LocalName switch
            {
                "sitemapindex" => true,
                "urlset" => false,
                _ => throw new InvalidOperationException("KNOWLEDGE_CONNECTOR_SOURCE: the document is not a sitemap (expected urlset or sitemapindex)"),
            };
            var locations = new List<string>();
            var truncated = ReadLocations(reader, reader.NamespaceURI, locations, maxLocations);
            return new SitemapDocument(isIndex, locations, truncated);
        }
        catch (XmlException e)
        {
            throw new InvalidOperationException($"KNOWLEDGE_CONNECTOR_SOURCE: the sitemap is not valid XML or declares a DTD (line {e.LineNumber})", e);
        }
    }

    private static bool ReadLocations(XmlReader reader, string ns, List<string> locations, int maxLocations)
    {
        while (!reader.EOF)
        {
            if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "loc" && reader.NamespaceURI == ns)
            {
                if (locations.Count >= maxLocations)
                    return true;
                locations.Add(reader.ReadElementContentAsString().Trim());
            }
            else
            {
                reader.Read();
            }
        }
        return false;
    }
}
