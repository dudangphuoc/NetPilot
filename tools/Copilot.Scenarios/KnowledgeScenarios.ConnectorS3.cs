using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Connectors.S3;
using Copilot.Security;

namespace Copilot.Scenarios;

public static partial class KnowledgeScenarios
{
    private const string S3AccessKey = "AKTEST";
    private const string S3Secret = "scenario-s3-secret-key";
    private const string S3Region = "us-east-1";
    private const string S3Bucket = "kb-bucket";
    private const string S3Token = "1/tok+en==";

    private const string S3Page1 = """
        <?xml version="1.0" encoding="UTF-8"?>
        <ListBucketResult xmlns="http://s3.amazonaws.com/doc/2006-03-01/">
          <Name>kb-bucket</Name><Prefix>docs/</Prefix><KeyCount>2</KeyCount><MaxKeys>1000</MaxKeys><EncodingType>url</EncodingType>
          <IsTruncated>true</IsTruncated><NextContinuationToken>1/tok+en==</NextContinuationToken>
          <Contents><Key>docs/</Key><LastModified>2026-12-01T00:00:00.000Z</LastModified><ETag>&quot;d41d8cd98f00b204e9800998ecf8427e&quot;</ETag><Size>0</Size></Contents>
          <Contents><Key>docs/a.md</Key><LastModified>2026-12-01T00:00:00.000Z</LastModified><ETag>&quot;etag-a&quot;</ETag><Size>8</Size><StorageClass>STANDARD</StorageClass></Contents>
        </ListBucketResult>
        """;

    private const string S3Page2 = """
        <?xml version="1.0" encoding="UTF-8"?>
        <ListBucketResult xmlns="http://s3.amazonaws.com/doc/2006-03-01/">
          <Name>kb-bucket</Name><Prefix>docs/</Prefix><KeyCount>2</KeyCount><MaxKeys>1000</MaxKeys><EncodingType>url</EncodingType><IsTruncated>false</IsTruncated>
          <Contents><Key>docs/notes+v2%2B.txt</Key><LastModified>2026-12-01T00:00:00.000Z</LastModified><ETag>"etag-b"</ETag><Size>3</Size></Contents>
          <Contents><Key>docs/bad%01.md</Key><LastModified>2026-12-01T00:00:00.000Z</LastModified><ETag>"etag-x"</ETag><Size>1</Size></Contents>
          <Contents><Key>docs/c.png</Key><LastModified>2026-12-01T00:00:00.000Z</LastModified><ETag>"etag-c"</ETag><Size>3</Size></Contents>
        </ListBucketResult>
        """;

    private static IEnumerable<Scenario> S3ConnectorScenarios(RunsFixture f)
    {
        yield return new("knowledge_connector_s3_lists_pages_and_signs", () => S3ListsPagesAndSigns(f));
        yield return new("knowledge_connector_s3_file_limit", () => S3FileLimit(f));
        yield return new("knowledge_connector_s3_validates_config_and_refuses_dtd", () => Task.FromResult(S3ValidatesConfig(f)));
        yield return new("files_s3_blob_store_signing_unchanged", S3BlobStoreSigningUnchanged);
    }

    private static async Task<string?> S3ListsPagesAndSigns(RunsFixture f)
    {
        await using var server = new FakeHttpServer { Handler = S3Handler }.Start();
        using var http = new HttpClient();
        var source = S3Source(f);
        var scan = new ConnectorScan();
        var found = new List<(string Id, string Name, string Version, string Text)>();
        await foreach (var e in source.ScanAsync(S3Session(server.BaseUri, S3Secret, 1000, 1024, http), scan, CancellationToken.None))
            found.Add((e.ExternalId, e.Name, e.Version, Encoding.UTF8.GetString(await e.ReadAsync(CancellationToken.None))));
        var expected = "docs/a.md|a.md|etag-a|# Body A;docs/notes v2+.txt|notes v2+.txt|etag-b|notes b";
        var actual = string.Join(';', found.Select(x => $"{x.Id}|{x.Name}|{x.Version}|{x.Text}"));
        if (actual != expected) return $"entries: {actual}";
        if (scan.Truncated) return "full listing reported as truncated";
        if (!server.Requests.Any(r => r.StartsWith("GET /kb-bucket?", StringComparison.Ordinal) && r.Contains("continuation-token=1%2Ftok%2Ben%3D%3D", StringComparison.Ordinal)))
            return "page 2 was not requested with the continuation token: " + string.Join(" | ", server.Requests);
        lock (server.Headers)
            if (server.Headers.Any(h => !(h["Authorization"] ?? "").StartsWith($"AWS4-HMAC-SHA256 Credential={S3AccessKey}/", StringComparison.Ordinal) || h["x-amz-date"] is null))
                return "a request is missing the SigV4 headers";
        return await S3TruncatesAndRejectsBadSecret(f, server, http);
    }

    private static async Task<string?> S3TruncatesAndRejectsBadSecret(RunsFixture f, FakeHttpServer server, HttpClient http)
    {
        var source = S3Source(f);
        var scan = new ConnectorScan();
        var ids = new List<string>();
        await foreach (var e in source.ScanAsync(S3Session(server.BaseUri, S3Secret, 2, 1024, http), scan, CancellationToken.None)) ids.Add(e.ExternalId);
        if (!scan.Truncated || string.Join(',', ids) != "docs/a.md") return $"MaxListed 2: truncated={scan.Truncated}, ids={string.Join(',', ids)}";
        try
        {
            await foreach (var _ in source.ScanAsync(S3Session(server.BaseUri, "wrong-secret-value", 100, 1024, http), new ConnectorScan(), CancellationToken.None)) { }
            return "a wrong secret key was accepted by the signature check";
        }
        catch (InvalidOperationException e) when (e.Message == "KNOWLEDGE_CONNECTOR_SOURCE: S3 list failed (403)")
        {
            return null;
        }
    }

    private static async Task<string?> S3FileLimit(RunsFixture f)
    {
        await using var server = new FakeHttpServer { Handler = S3Handler }.Start();
        using var http = new HttpClient();
        var source = S3Source(f);
        var session = S3Session(server.BaseUri, S3Secret, 1000, 4, http);
        var errors = new List<string>();
        await foreach (var e in source.ScanAsync(session, new ConnectorScan(), CancellationToken.None))
        {
            try
            {
                await e.ReadAsync(CancellationToken.None);
                errors.Add($"{e.ExternalId}: read past MaxFileBytes");
            }
            catch (InvalidOperationException x) when (x.Message.StartsWith("KNOWLEDGE_CONNECTOR_LIMIT", StringComparison.Ordinal)) { }
        }
        if (errors.Count > 0) return string.Join("; ", errors);
        var reads = server.Requests.Where(r => r.StartsWith("GET /kb-bucket/", StringComparison.Ordinal)).ToList();
        return reads is ["GET /kb-bucket/docs/notes%20v2%2B.txt"] ? null : "object reads: " + string.Join(" | ", reads);
    }

    private static string? S3ValidatesConfig(RunsFixture f)
    {
        var source = S3Source(f);
        var good = S3Config(new Uri("https://minio.example.test:9000"));
        source.Validate(good, hasSecret: true);
        source.Validate(new Dictionary<string, string>(good) { ["extensions"] = "md, .TXT" }, hasSecret: true);
        if (source.Endpoints(good) is not [{ Authority: "minio.example.test:9000" }]) return "endpoints";
        (string Key, string Value)[] bad =
        [
            ("endpoint", "ftp://minio.example.test"), ("endpoint", "https://user:pw@minio.example.test"), ("endpoint", "https://minio.example.test/base"),
            ("bucket", "Kb_Bucket"), ("bucket", "ab"), ("access_key", ""), ("access_key", "a/b"), ("extensions", ".md,.exe"), ("surprise", "1"),
        ];
        foreach (var (key, value) in bad)
        {
            var config = new Dictionary<string, string>(good) { [key] = value };
            try { source.Validate(config, hasSecret: true); return $"accepted {key}={value}"; }
            catch (Copilot.Cqrs.InvalidArgumentException) { }
        }
        try { source.Validate(good, hasSecret: false); return "accepted a missing secret"; }
        catch (Copilot.Cqrs.InvalidArgumentException) { }
        const string dtd = """<?xml version="1.0"?><!DOCTYPE x [<!ENTITY e "boom">]><ListBucketResult><Contents><Key>&e;.md</Key></Contents></ListBucketResult>""";
        try { S3ObjectList.Parse(Encoding.UTF8.GetBytes(dtd)); return "a DTD was processed"; }
        catch (InvalidOperationException e) when (e.Message.StartsWith("KNOWLEDGE_CONNECTOR_SOURCE", StringComparison.Ordinal)) { return null; }
    }

    private static async Task<string?> S3BlobStoreSigningUnchanged()
    {
        var seen = new ConcurrentQueue<(string Method, string RawUrl, string Authorization, string AmzDate, string Fault)>();
        await using var server = new FakeHttpServer
        {
            Handler = r =>
            {
                var body = S3ReadBody(r);
                var fault = S3SignatureFault(r, body, S3Secret) ?? "";
                seen.Enqueue((r.HttpMethod, r.RawUrl ?? "", r.Headers["Authorization"] ?? "", r.Headers["x-amz-date"] ?? "", fault));
                return new FakeResponse(fault.Length == 0 ? 200 : 403, "blob"u8.ToArray());
            },
        }.Start();
        var options = new S3Options(server.BaseUri, "copilot-files", S3Region, S3AccessKey, S3Secret, "files/");
        var store = new S3BlobStore(new HttpClient(), options, new SystemClock(TimeProvider.System));
        const string key = "files/a b/ä+c (1).md";
        var fileId = Guid.Parse("0193a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b");
        var content = "hello"u8.ToArray();
        await store.PutObjectAsync(key, content, "text/markdown", CancellationToken.None);
        await store.GetAsync(key, CancellationToken.None);
        await store.DeleteObjectAsync(key, CancellationToken.None);
        await store.EnsureBucketAsync(CancellationToken.None);
        await store.PutAsync(fileId, content, "text/plain", CancellationToken.None);
        (string Method, string Path, byte[]? Body)[] calls =
        [
            ("PUT", "/copilot-files/" + key, content), ("GET", "/copilot-files/" + key, null), ("DELETE", "/copilot-files/" + key, null),
            ("PUT", "/copilot-files", []), ("PUT", "/copilot-files/files/" + fileId.ToString("N"), content),
        ];
        return S3CompareWithLegacy(options, calls, [.. seen]);
    }

    private static string? S3CompareWithLegacy(S3Options options, (string Method, string Path, byte[]? Body)[] calls,
        (string Method, string RawUrl, string Authorization, string AmzDate, string Fault)[] seen)
    {
        if (seen.Length != calls.Length) return $"expected {calls.Length} requests, got {seen.Length}";
        for (var i = 0; i < calls.Length; i++)
        {
            var (method, path, body) = calls[i];
            var (legacyUrl, legacyAuth) = S3LegacySign(options, method, path, body, seen[i].AmzDate);
            if (seen[i].Fault.Length > 0) return $"{method} {path}: {seen[i].Fault}";
            if (seen[i].Method != method || seen[i].RawUrl != legacyUrl) return $"{method} {path}: sent {seen[i].Method} {seen[i].RawUrl}, legacy {legacyUrl}";
            if (seen[i].Authorization != legacyAuth) return $"{method} {path}: Authorization differs from the legacy signer";
        }
        return null;
    }

    private static (string Url, string Authorization) S3LegacySign(S3Options options, string method, string path, byte[]? body, string amzDate)
    {
        var date = amzDate[..8];
        var payloadHash = Convert.ToHexStringLower(SHA256.HashData(body ?? []));
        var host = options.Endpoint.IsDefaultPort ? options.Endpoint.Host : options.Endpoint.Host + ":" + options.Endpoint.Port;
        var canonicalPath = string.Join('/', path.Split('/').Select(Uri.EscapeDataString));
        var canonical = $"{method}\n{canonicalPath}\n\nhost:{host}\nx-amz-content-sha256:{payloadHash}\nx-amz-date:{amzDate}\n\nhost;x-amz-content-sha256;x-amz-date\n{payloadHash}";
        var scope = $"{date}/{options.Region}/s3/aws4_request";
        var toSign = $"AWS4-HMAC-SHA256\n{amzDate}\n{scope}\n{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)))}";
        var signature = Convert.ToHexStringLower(HMACSHA256.HashData(S3SigningKey(options.SecretKey, date, options.Region), Encoding.UTF8.GetBytes(toSign)));
        return (new Uri(options.Endpoint, canonicalPath).PathAndQuery,
            $"AWS4-HMAC-SHA256 Credential={options.AccessKey}/{scope}, SignedHeaders=host;x-amz-content-sha256;x-amz-date, Signature={signature}");
    }

    private static FakeResponse S3Handler(HttpListenerRequest r)
    {
        var body = S3ReadBody(r);
        if (S3SignatureFault(r, body, S3Secret) is { } fault) return new FakeResponse(403, Encoding.UTF8.GetBytes(fault), "text/plain");
        var raw = r.RawUrl ?? "/";
        var path = Uri.UnescapeDataString(raw.Split('?')[0]);
        return path switch
        {
            "/kb-bucket" when r.QueryString["list-type"] == "2" && r.QueryString["prefix"] == "docs/" && r.QueryString["encoding-type"] == "url" =>
                new FakeResponse(200, Encoding.UTF8.GetBytes(r.QueryString["continuation-token"] == S3Token ? S3Page2 : S3Page1), "application/xml"),
            "/kb-bucket/docs/a.md" => new FakeResponse(200, "# Body A"u8.ToArray(), "text/markdown"),
            "/kb-bucket/docs/notes v2+.txt" => new FakeResponse(200, "notes b"u8.ToArray(), "text/plain"),
            _ => new FakeResponse(404, []),
        };
    }

    private static string? S3SignatureFault(HttpListenerRequest r, byte[] body, string secret)
    {
        var auth = r.Headers["Authorization"] ?? "";
        var amzDate = r.Headers["x-amz-date"] ?? "";
        var payload = r.Headers["x-amz-content-sha256"] ?? "";
        if (amzDate.Length != 16 || !auth.StartsWith($"AWS4-HMAC-SHA256 Credential={S3AccessKey}/", StringComparison.Ordinal)) return "missing SigV4 headers";
        if (payload != Convert.ToHexStringLower(SHA256.HashData(body))) return "payload hash mismatch";
        var raw = r.RawUrl ?? "/";
        var mark = raw.IndexOf('?');
        var path = mark < 0 ? raw : raw[..mark];
        var query = mark < 0 ? "" : raw[(mark + 1)..];
        var canonicalPath = string.Join('/', path.Split('/').Select(s => S3Encode(Uri.UnescapeDataString(s))));
        var canonical = $"{r.HttpMethod}\n{canonicalPath}\n{S3CanonicalQuery(query)}\nhost:{r.Headers["Host"]}\nx-amz-content-sha256:{payload}\nx-amz-date:{amzDate}\n\n"
            + $"host;x-amz-content-sha256;x-amz-date\n{payload}";
        var scope = $"{amzDate[..8]}/{S3Region}/s3/aws4_request";
        var toSign = $"AWS4-HMAC-SHA256\n{amzDate}\n{scope}\n{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)))}";
        var signature = Convert.ToHexStringLower(HMACSHA256.HashData(S3SigningKey(secret, amzDate[..8], S3Region), Encoding.UTF8.GetBytes(toSign)));
        var expected = $"AWS4-HMAC-SHA256 Credential={S3AccessKey}/{scope}, SignedHeaders=host;x-amz-content-sha256;x-amz-date, Signature={signature}";
        return auth == expected ? null : "signature mismatch";
    }

    private static string S3CanonicalQuery(string query) =>
        string.Join('&', query.Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Split('=', 2))
            .Select(p => (Key: S3Encode(Uri.UnescapeDataString(p[0])), Value: S3Encode(Uri.UnescapeDataString(p.Length > 1 ? p[1] : ""))))
            .OrderBy(p => p.Key, StringComparer.Ordinal)
            .ThenBy(p => p.Value, StringComparer.Ordinal)
            .Select(p => p.Key + "=" + p.Value));

    private static string S3Encode(string value)
    {
        var text = new StringBuilder();
        foreach (var b in Encoding.UTF8.GetBytes(value))
        {
            if (b is >= (byte)'A' and <= (byte)'Z' or >= (byte)'a' and <= (byte)'z' or >= (byte)'0' and <= (byte)'9' or (byte)'-' or (byte)'.' or (byte)'_' or (byte)'~')
                text.Append((char)b);
            else
                text.Append('%').Append(b.ToString("X2", CultureInfo.InvariantCulture));
        }
        return text.ToString();
    }

    private static byte[] S3SigningKey(string secret, string date, string region)
    {
        var key = HMACSHA256.HashData(Encoding.UTF8.GetBytes("AWS4" + secret), Encoding.UTF8.GetBytes(date));
        key = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(region));
        key = HMACSHA256.HashData(key, "s3"u8);
        return HMACSHA256.HashData(key, "aws4_request"u8);
    }

    private static byte[] S3ReadBody(HttpListenerRequest r)
    {
        using var buffer = new MemoryStream();
        r.InputStream.CopyTo(buffer);
        return buffer.ToArray();
    }

    private static IConnectorSource S3Source(RunsFixture f) => f.Get<IEnumerable<IConnectorSource>>().Single(s => s.Kind == ConnectorKinds.S3);

    private static Dictionary<string, string> S3Config(Uri endpoint) => new()
    {
        ["endpoint"] = endpoint.ToString(),
        ["bucket"] = S3Bucket,
        ["prefix"] = "docs/",
        ["access_key"] = S3AccessKey,
    };

    private static ConnectorSession S3Session(Uri endpoint, string secret, int maxListed, int maxFileBytes, HttpClient http) =>
        new(Guid.CreateVersion7(), Guid.CreateVersion7(), S3Config(endpoint), secret, "", new Dictionary<string, string>(), new HashSet<string> { ".md", ".txt" }, http,
            new ConnectorLimits(maxListed, maxFileBytes, 1 << 20, 1 << 20, 100, 10));
}
