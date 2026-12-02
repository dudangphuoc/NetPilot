using System.Net;
using System.Security.Cryptography;
using System.Text;
using Copilot.Security;

namespace Copilot.Modules.Files.Storage;

public sealed class S3BlobStore(HttpClient http, S3Options options, IClock clock) : IFileBlobStore
{
    public async Task<string?> PutAsync(Guid fileId, byte[] content, string mediaType, CancellationToken ct)
    {
        var key = options.Prefix + fileId.ToString("N");
        using var request = Sign(HttpMethod.Put, "/" + options.Bucket + "/" + key, content);
        request.Content!.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(mediaType);
        using var response = await http.SendAsync(request, ct);
        await EnsureAsync(response, "PUT", ct);
        return key;
    }

    public async Task<string?> PutObjectAsync(string key, byte[] content, string mediaType, CancellationToken ct)
    {
        using var request = Sign(HttpMethod.Put, "/" + options.Bucket + "/" + key, content);
        request.Content!.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(mediaType);
        using var response = await http.SendAsync(request, ct);
        await EnsureAsync(response, "PUT", ct);
        return key;
    }

    public async Task DeleteObjectAsync(string key, CancellationToken ct)
    {
        using var request = Sign(HttpMethod.Delete, "/" + options.Bucket + "/" + key, null);
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return;
        await EnsureAsync(response, "DELETE", ct);
    }

    public async Task<byte[]> GetAsync(string key, CancellationToken ct)
    {
        using var request = Sign(HttpMethod.Get, "/" + options.Bucket + "/" + key, null);
        using var response = await http.SendAsync(request, ct);
        await EnsureAsync(response, "GET", ct);
        return await response.Content.ReadAsByteArrayAsync(ct);
    }

    public async Task EnsureBucketAsync(CancellationToken ct)
    {
        using var request = Sign(HttpMethod.Put, "/" + options.Bucket, []);
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.Conflict) return;
        await EnsureAsync(response, "PUT bucket", ct);
    }

    private HttpRequestMessage Sign(HttpMethod method, string path, byte[]? body)
    {
        var now = clock.UtcNow.UtcDateTime;
        var amzDate = now.ToString("yyyyMMdd'T'HHmmss'Z'", System.Globalization.CultureInfo.InvariantCulture);
        var date = amzDate[..8];
        var payloadHash = Hex(SHA256.HashData(body ?? []));
        var host = options.Endpoint.IsDefaultPort ? options.Endpoint.Host : options.Endpoint.Host + ":" + options.Endpoint.Port;
        var canonicalPath = string.Join('/', path.Split('/').Select(Uri.EscapeDataString));
        var canonical = $"{method.Method}\n{canonicalPath}\n\nhost:{host}\nx-amz-content-sha256:{payloadHash}\nx-amz-date:{amzDate}\n\nhost;x-amz-content-sha256;x-amz-date\n{payloadHash}";
        var scope = $"{date}/{options.Region}/s3/aws4_request";
        var toSign = $"AWS4-HMAC-SHA256\n{amzDate}\n{scope}\n{Hex(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)))}";
        var signature = Hex(HMACSHA256.HashData(SigningKey(date), Encoding.UTF8.GetBytes(toSign)));
        var request = new HttpRequestMessage(method, new Uri(options.Endpoint, canonicalPath));
        request.Headers.TryAddWithoutValidation("x-amz-date", amzDate);
        request.Headers.TryAddWithoutValidation("x-amz-content-sha256", payloadHash);
        request.Headers.TryAddWithoutValidation("Authorization",
            $"AWS4-HMAC-SHA256 Credential={options.AccessKey}/{scope}, SignedHeaders=host;x-amz-content-sha256;x-amz-date, Signature={signature}");
        if (body is not null) request.Content = new ByteArrayContent(body);
        return request;
    }

    private byte[] SigningKey(string date)
    {
        var key = HMACSHA256.HashData(Encoding.UTF8.GetBytes("AWS4" + options.SecretKey), Encoding.UTF8.GetBytes(date));
        key = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(options.Region));
        key = HMACSHA256.HashData(key, "s3"u8);
        return HMACSHA256.HashData(key, "aws4_request"u8);
    }

    private static string Hex(byte[] bytes) => Convert.ToHexStringLower(bytes);

    private static async Task EnsureAsync(HttpResponseMessage response, string what, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;
        var body = await response.Content.ReadAsStringAsync(ct);
        throw new HttpRequestException($"S3 {what} failed: {(int)response.StatusCode} {body[..Math.Min(body.Length, 300)]}", null, response.StatusCode);
    }
}
