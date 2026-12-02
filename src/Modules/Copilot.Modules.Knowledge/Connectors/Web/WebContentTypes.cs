using System.Net.Http.Headers;
using System.Text;

namespace Copilot.Modules.Knowledge.Connectors.Web;

public static class WebContentTypes
{
    public static WebContent Classify(MediaTypeHeaderValue? type) => type?.MediaType?.ToLowerInvariant() switch
    {
        "text/html" => WebContent.Html,
        "text/plain" => WebContent.Plain,
        "text/markdown" => WebContent.Markdown,
        "application/pdf" => WebContent.Pdf,
        _ => WebContent.Unsupported,
    };

    public static string Extension(WebContent content) => content switch
    {
        WebContent.Markdown => ".md",
        WebContent.Pdf => ".pdf",
        _ => ".txt",
    };

    public static bool Allowed(WebContent content, IReadOnlySet<string> extensions)
    {
        if (extensions.Count == 0)
            return true;
        return content switch
        {
            WebContent.Html => Has(extensions, ".html") || Has(extensions, ".txt"),
            _ => Has(extensions, Extension(content)),
        };
    }

    public static byte[] Convert(WebContent content, byte[] body, string? charset)
    {
        if (content == WebContent.Pdf)
            return body;
        var encoding = Resolve(charset);
        var text = encoding.GetString(body);
        if (text.Length > 0 && text[0] == '﻿')
            text = text[1..];
        if (content == WebContent.Html)
            text = HtmlText.ToPlain(text);
        return Encoding.UTF8.GetBytes(text);
    }

    private static bool Has(IReadOnlySet<string> extensions, string extension) =>
        extensions.Contains(extension) || extensions.Contains(extension[1..]) || extensions.Contains(extension.ToUpperInvariant());

    private static Encoding Resolve(string? charset)
    {
        if (string.IsNullOrWhiteSpace(charset))
            return Encoding.UTF8;
        try
        {
            return Encoding.GetEncoding(charset.Trim().Trim('"'));
        }
        catch (ArgumentException)
        {
            return Encoding.UTF8;
        }
    }
}
