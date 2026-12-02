using System.Text;

namespace Copilot.Modules.Knowledge.Connectors.Web;

public static class WebAddress
{
    private const int MaxSlug = 80;

    public static string ExternalId(Uri url) => url.GetComponents(UriComponents.HttpRequestUrl, UriFormat.UriEscaped);

    public static bool SameOrigin(Uri a, Uri b) =>
        Uri.Compare(a, b, UriComponents.SchemeAndServer, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0;

    public static Uri? Page(string loc, Uri origin)
    {
        if (!Uri.TryCreate(loc.Trim(), UriKind.Absolute, out var url))
            return null;
        if (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps)
            return null;
        if (url.UserInfo.Length > 0 || !SameOrigin(url, origin))
            return null;
        return url;
    }

    public static string Slug(Uri url)
    {
        var path = Uri.UnescapeDataString(url.AbsolutePath).ToLowerInvariant();
        var slug = new StringBuilder(MaxSlug);
        foreach (var c in path)
        {
            if (slug.Length >= MaxSlug)
                break;
            if (c is >= 'a' and <= 'z' or >= '0' and <= '9')
                slug.Append(c);
            else if (slug.Length > 0 && slug[^1] != '-')
                slug.Append('-');
        }
        var result = slug.ToString().Trim('-');
        return result.Length == 0 ? "index" : result;
    }
}
