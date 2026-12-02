using System.Net;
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

    private HttpRequestMessage Sign(HttpMethod method, string path, byte[]? body) =>
        S3Signer.Sign(method, options.Endpoint, path, [], body, options.Region, options.AccessKey, options.SecretKey, clock.UtcNow.UtcDateTime);

    private static async Task EnsureAsync(HttpResponseMessage response, string what, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;
        var body = await response.Content.ReadAsStringAsync(ct);
        throw new HttpRequestException($"S3 {what} failed: {(int)response.StatusCode} {body[..Math.Min(body.Length, 300)]}", null, response.StatusCode);
    }
}
