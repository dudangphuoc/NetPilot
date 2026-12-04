using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Copilot.Modules.Tasks.GitHub.Api;

public sealed class GitHubHttp(GitHubAppOptions options)
{
    private const string UserAgent = "copilot-tasks";
    private readonly HttpClient _client = new() { Timeout = TimeSpan.FromSeconds(60) };

    public Task<JsonDocument> GetJsonAsync(string path, string token, CancellationToken ct) => SendJsonAsync(HttpMethod.Get, path, token, null, ct);

    public async Task<JsonDocument> SendJsonAsync(HttpMethod method, string path, string? bearer, string? json, CancellationToken ct)
    {
        using var request = Request(method, new Uri(options.ApiUrl, path), bearer, "application/vnd.github+json");
        if (json is not null) request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await _client.SendAsync(request, ct);
        await RequireSuccessAsync(response, ct);
        return await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
    }

    public async Task<(JsonDocument? Doc, string? ETag)> GetJsonIfChangedAsync(string path, string token, string? etag, CancellationToken ct)
    {
        using var request = Request(HttpMethod.Get, new Uri(options.ApiUrl, path), token, "application/vnd.github+json");
        if (etag is not null) request.Headers.TryAddWithoutValidation("If-None-Match", etag);
        using var response = await _client.SendAsync(request, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotModified) return (null, etag);
        await RequireSuccessAsync(response, ct);
        var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        return (doc, response.Headers.ETag?.ToString());
    }

    public async Task<(string Text, bool Truncated)> GetTextAsync(string path, string token, string accept, int maxBytes, CancellationToken ct)
    {
        using var request = Request(HttpMethod.Get, new Uri(options.ApiUrl, path), token, accept);
        using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        await RequireSuccessAsync(response, ct);
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        var buffer = new byte[maxBytes + 1];
        var read = 0;
        while (read < buffer.Length && await stream.ReadAsync(buffer.AsMemory(read), ct) is var n and > 0) read += n;
        var truncated = read > maxBytes;
        var length = Math.Min(read, maxBytes);
        while (truncated && length > 0 && (buffer[length] & 0xC0) == 0x80) length--;
        return (Encoding.UTF8.GetString(buffer, 0, length), truncated);
    }

    public async Task<JsonDocument> PostFormAsync(string path, KeyValuePair<string, string>[] form, CancellationToken ct)
    {
        using var request = Request(HttpMethod.Post, new Uri(options.BaseUrl, path), null, "application/json");
        request.Content = new FormUrlEncodedContent(form);
        using var response = await _client.SendAsync(request, ct);
        await RequireSuccessAsync(response, ct);
        return await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
    }

    private static HttpRequestMessage Request(HttpMethod method, Uri uri, string? bearer, string accept)
    {
        var request = new HttpRequestMessage(method, uri);
        request.Headers.UserAgent.ParseAdd(UserAgent);
        request.Headers.Accept.ParseAdd(accept);
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        if (bearer is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        return request;
    }

    private static async Task RequireSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;
        var text = await response.Content.ReadAsStringAsync(ct);
        var message = text;
        try
        {
            using var doc = JsonDocument.Parse(text);
            if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("message", out var m)) message = m.GetString() ?? text;
        }
        catch (JsonException) { }
        throw new GitHubApiException(response.StatusCode, message.Length > 300 ? message[..300] : message);
    }
}
