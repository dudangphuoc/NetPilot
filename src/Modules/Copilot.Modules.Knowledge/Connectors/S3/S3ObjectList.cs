using System.Globalization;
using System.Xml;

namespace Copilot.Modules.Knowledge.Connectors.S3;

public sealed record S3ObjectList(IReadOnlyList<S3ListedObject> Objects, bool IsTruncated, string NextToken)
{
    private static readonly XmlReaderSettings Settings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        IgnoreComments = true,
        IgnoreWhitespace = true,
        IgnoreProcessingInstructions = true,
    };

    public static S3ObjectList Parse(byte[] xml)
    {
        try
        {
            using var reader = XmlReader.Create(new MemoryStream(xml), Settings);
            reader.MoveToContent();
            if (reader.LocalName != "ListBucketResult") throw Invalid();
            var objects = new List<S3ListedObject>();
            var truncated = false;
            var next = "";
            var urlEncoded = false;
            foreach (var name in Children(reader))
            {
                switch (name)
                {
                    case "Contents": objects.Add(ReadObject(reader)); break;
                    case "IsTruncated": truncated = string.Equals(reader.ReadElementContentAsString().Trim(), "true", StringComparison.OrdinalIgnoreCase); break;
                    case "NextContinuationToken": next = reader.ReadElementContentAsString(); break;
                    case "EncodingType": urlEncoded = string.Equals(reader.ReadElementContentAsString().Trim(), "url", StringComparison.OrdinalIgnoreCase); break;
                    default: reader.Skip(); break;
                }
            }
            return new S3ObjectList(urlEncoded ? [.. objects.Select(o => o with { Key = DecodeKey(o.Key) })] : objects, truncated, next);
        }
        catch (XmlException)
        {
            throw Invalid();
        }
    }

    private static S3ListedObject ReadObject(XmlReader reader)
    {
        string key = "", etag = "", size = "", modified = "";
        foreach (var name in Children(reader))
        {
            switch (name)
            {
                case "Key": key = reader.ReadElementContentAsString(); break;
                case "ETag": etag = reader.ReadElementContentAsString(); break;
                case "Size": size = reader.ReadElementContentAsString(); break;
                case "LastModified": modified = reader.ReadElementContentAsString(); break;
                default: reader.Skip(); break;
            }
        }
        return new S3ListedObject(key, etag, long.TryParse(size.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var bytes) ? bytes : 0, modified.Trim());
    }

    private static IEnumerable<string> Children(XmlReader reader)
    {
        if (reader.IsEmptyElement)
        {
            reader.Read();
            yield break;
        }
        reader.Read();
        while (reader.NodeType != XmlNodeType.EndElement && !reader.EOF)
        {
            if (reader.NodeType == XmlNodeType.Element) yield return reader.LocalName;
            else reader.Read();
        }
        if (reader.NodeType == XmlNodeType.EndElement) reader.Read();
    }

    private static string DecodeKey(string key) => Uri.UnescapeDataString(key.Replace('+', ' '));

    private static InvalidOperationException Invalid() => new("KNOWLEDGE_CONNECTOR_SOURCE: S3 list response is not a ListBucketResult document");
}
