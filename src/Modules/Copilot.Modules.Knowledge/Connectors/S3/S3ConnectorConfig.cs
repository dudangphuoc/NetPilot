using Copilot.Cqrs;

namespace Copilot.Modules.Knowledge.Connectors.S3;

public sealed record S3ConnectorConfig(Uri Endpoint, string Bucket, string Prefix, string Region, string AccessKey)
{
    private const int MaxPrefixLength = 1024;

    private static readonly HashSet<string> Keys = ["endpoint", "bucket", "prefix", "region", "access_key", ConnectorConfig.ExtensionsKey];

    public static S3ConnectorConfig Parse(IReadOnlyDictionary<string, string> config)
    {
        foreach (var key in config.Keys)
            if (!Keys.Contains(key)) throw Error($"config: unknown key {key}");
        ConnectorConfig.Extensions(config);
        var region = config.GetValueOrDefault("region", "").Trim();
        return new S3ConnectorConfig(
            ParseEndpoint(config.GetValueOrDefault("endpoint", "").Trim()),
            ParseBucket(config.GetValueOrDefault("bucket", "").Trim()),
            ParsePrefix(config.GetValueOrDefault("prefix", "")),
            ParseRegion(region.Length == 0 ? "us-east-1" : region),
            ParseAccessKey(config.GetValueOrDefault("access_key", "").Trim()));
    }

    private static Uri ParseEndpoint(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw Error("endpoint: an http or https URL is required");
        if (uri.UserInfo.Length > 0) throw Error("endpoint: credentials in the URL are not allowed");
        if (uri.AbsolutePath != "/" || uri.Query.Length > 0 || uri.Fragment.Length > 0)
            throw Error("endpoint: only scheme, host and port (path-style addressing adds the bucket)");
        return uri;
    }

    private static string ParseBucket(string value)
    {
        var valid = value.Length is >= 3 and <= 63
            && value.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '.' or '-')
            && char.IsAsciiLetterOrDigit(value[0]) && char.IsAsciiLetterOrDigit(value[^1]);
        return valid ? value : throw Error("bucket: 3-63 characters a-z, 0-9, '.', '-', starting and ending with a letter or digit");
    }

    private static string ParsePrefix(string value) =>
        value.Length <= MaxPrefixLength && !value.Any(char.IsControl) ? value : throw Error($"prefix: at most {MaxPrefixLength} characters, no control characters");

    private static string ParseRegion(string value) =>
        value.Length <= 64 && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_') ? value : throw Error("region: letters, digits, '-' or '_' (max 64)");

    private static string ParseAccessKey(string value) =>
        value.Length is >= 1 and <= 128 && value.All(c => c is > ' ' and <= '~' and not ',' and not '/')
            ? value
            : throw Error("access_key: required, 1-128 printable characters without spaces, ',' or '/'");

    private static InvalidArgumentException Error(string message) => new("VALIDATION_FAILED", message);
}
