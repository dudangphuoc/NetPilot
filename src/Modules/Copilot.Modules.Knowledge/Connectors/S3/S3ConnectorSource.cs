using System.Runtime.CompilerServices;
using Copilot.Cqrs;
using Copilot.Modules.Files.Storage;
using Copilot.Security;

namespace Copilot.Modules.Knowledge.Connectors.S3;

public sealed class S3ConnectorSource(IClock clock) : IConnectorSource
{
    private const int ListResponseLimit = 16 * 1024 * 1024;
    private const int MaxKeyLength = 1024;
    private const int MaxNameLength = 255;

    public string Kind => ConnectorKinds.S3;

    public void Validate(IReadOnlyDictionary<string, string> config, bool hasSecret)
    {
        S3ConnectorConfig.Parse(config);
        if (!hasSecret) throw new InvalidArgumentException("VALIDATION_FAILED", "secret: the S3 secret key is required");
    }

    public IReadOnlyList<Uri> Endpoints(IReadOnlyDictionary<string, string> config) => [S3ConnectorConfig.Parse(config).Endpoint];

    public async IAsyncEnumerable<ConnectorEntry> ScanAsync(ConnectorSession session, ConnectorScan scan, [EnumeratorCancellation] CancellationToken ct)
    {
        var config = S3ConnectorConfig.Parse(session.Config);
        if (session.Secret.Length == 0) throw new InvalidOperationException("KNOWLEDGE_CONNECTOR_SOURCE: the S3 secret key is missing");
        var listed = 0;
        var pages = 0;
        var token = "";
        while (true)
        {
            var page = await ListAsync(session, config, token, ct);
            foreach (var item in page.Objects)
            {
                if (listed >= session.Limits.MaxListed)
                {
                    scan.Truncated = true;
                    yield break;
                }
                listed++;
                if (Entry(session, config, item) is { } entry) yield return entry;
            }
            if (!page.IsTruncated) yield break;
            if (page.NextToken.Length == 0 || page.NextToken == token)
                throw new InvalidOperationException("KNOWLEDGE_CONNECTOR_SOURCE: S3 list is truncated without a new continuation token");
            if (listed >= session.Limits.MaxListed || ++pages >= session.Limits.MaxListed / 1000 + 1)
            {
                scan.Truncated = true;
                yield break;
            }
            token = page.NextToken;
        }
    }

    private async Task<S3ObjectList> ListAsync(ConnectorSession session, S3ConnectorConfig config, string token, CancellationToken ct)
    {
        List<KeyValuePair<string, string>> query = [new("list-type", "2"), new("max-keys", "1000"), new("encoding-type", "url")];
        if (config.Prefix.Length > 0) query.Add(new("prefix", config.Prefix));
        if (token.Length > 0) query.Add(new("continuation-token", token));
        using var request = Sign(session, config, "/" + config.Bucket, query);
        using var response = await session.Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"KNOWLEDGE_CONNECTOR_SOURCE: S3 list failed ({(int)response.StatusCode})");
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        return S3ObjectList.Parse(await ConnectorIo.ReadAllAsync(stream, ListResponseLimit, ct));
    }

    private ConnectorEntry? Entry(ConnectorSession session, S3ConnectorConfig config, S3ListedObject item)
    {
        if (!Listable(item.Key)) return null;
        var name = FileName(item.Key);
        if (!session.Extensions.Contains(Path.GetExtension(name).ToLowerInvariant())) return null;
        var version = item.ETag.Replace("\"", "", StringComparison.Ordinal).Trim();
        if (version.Length == 0) version = $"lm:{item.LastModified}:{item.Size}";
        return new ConnectorEntry(item.Key, name, version, c => ReadAsync(session, config, item, c));
    }

    private async Task<byte[]> ReadAsync(ConnectorSession session, S3ConnectorConfig config, S3ListedObject item, CancellationToken ct)
    {
        var limit = session.Limits.MaxFileBytes;
        if (item.Size > limit) throw TooLarge(item.Key, limit);
        using var request = Sign(session, config, "/" + config.Bucket + "/" + item.Key, []);
        using var response = await session.Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"KNOWLEDGE_CONNECTOR_SOURCE: S3 get failed ({(int)response.StatusCode})");
        if (response.Content.Headers.ContentLength > limit) throw TooLarge(item.Key, limit);
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        return await ConnectorIo.ReadAllAsync(stream, limit, ct);
    }

    private HttpRequestMessage Sign(ConnectorSession session, S3ConnectorConfig config, string path, IReadOnlyList<KeyValuePair<string, string>> query) =>
        S3Signer.Sign(HttpMethod.Get, config.Endpoint, path, query, null, config.Region, config.AccessKey, session.Secret, clock.UtcNow.UtcDateTime);

    private static bool Listable(string key) =>
        key.Length is > 0 and <= MaxKeyLength
        && !key.EndsWith('/')
        && !key.Any(char.IsControl)
        && key.Split('/').All(segment => segment is not "." and not "..");

    private static string FileName(string key)
    {
        var name = key[(key.LastIndexOf('/') + 1)..].Replace('\\', '_');
        if (name.Length <= MaxNameLength) return name;
        var extension = Path.GetExtension(name);
        return extension.Length < MaxNameLength ? name[..(MaxNameLength - extension.Length)] + extension : name[..MaxNameLength];
    }

    private static InvalidOperationException TooLarge(string key, int limit) =>
        new($"KNOWLEDGE_CONNECTOR_LIMIT: {key} is larger than {limit} bytes");
}
