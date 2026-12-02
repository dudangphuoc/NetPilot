using System.Runtime.CompilerServices;
using System.Security.Cryptography;

namespace Copilot.Modules.Knowledge.Connectors.Git;

public sealed class GitConnectorSource : IConnectorSource
{
    public string Kind => ConnectorKinds.Git;

    public void Validate(IReadOnlyDictionary<string, string> config, bool hasSecret) => GitConfig.Parse(config);

    public IReadOnlyList<Uri> Endpoints(IReadOnlyDictionary<string, string> config) => [new Uri(GitConfig.Parse(config).BaseUrl)];

    public async IAsyncEnumerable<ConnectorEntry> ScanAsync(ConnectorSession session, ConnectorScan scan, [EnumeratorCancellation] CancellationToken ct)
    {
        var config = GitConfig.Parse(session.Config);
        var token = GitRequests.Token(session.Secret);
        var sha = await HeadAsync(session.Http, config, token, ct);
        scan.Cursor = sha;
        if (string.Equals(sha, session.Cursor, StringComparison.OrdinalIgnoreCase))
        {
            scan.Unchanged = true;
            yield break;
        }
        using var response = await ArchiveAsync(session.Http, config, sha, token, session.Limits, ct);
        await using var reader = new GitArchiveReader(await response.Content.ReadAsStreamAsync(ct), session.Limits,
            path => GitArchivePath.IsUnder(path, config.Path) && Accepts(session.Extensions, path));
        var listed = 0;
        while (await reader.NextAsync(ct) is { } file)
        {
            if (listed++ == session.Limits.MaxListed)
            {
                scan.Truncated = true;
                yield break;
            }
            yield return Entry(file, session.Limits.MaxFileBytes);
        }
    }

    private static async Task<string> HeadAsync(HttpClient http, GitConfig config, string token, CancellationToken ct)
    {
        using var request = GitRequests.Create(config, GitRequests.HeadUri(config), token, head: true);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        GitRequests.EnsureSuccess(config, response);
        return await GitRequests.ReadHeadAsync(config, response, ct);
    }

    private static async Task<HttpResponseMessage> ArchiveAsync(HttpClient http, GitConfig config, string sha, string token, ConnectorLimits limits,
        CancellationToken ct)
    {
        using var request = GitRequests.Create(config, GitRequests.ArchiveUri(config, sha), token, head: false);
        var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        try
        {
            GitRequests.EnsureSuccess(config, response);
            if (response.Content.Headers.ContentLength > limits.MaxArchiveBytes)
                throw new InvalidOperationException($"KNOWLEDGE_CONNECTOR_LIMIT: the archive is larger than {limits.MaxArchiveBytes} bytes");
            return response;
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    private static bool Accepts(IReadOnlySet<string> extensions, string path) =>
        extensions.Contains(Path.GetExtension(path).ToLowerInvariant());

    private static ConnectorEntry Entry(GitArchiveFile file, int maxFileBytes)
    {
        if (file.Content is not { } content)
            return new ConnectorEntry(file.Path, file.Name, $"size:{file.Length}",
                _ => Task.FromException<byte[]>(new InvalidOperationException($"KNOWLEDGE_CONNECTOR_LIMIT: more than {maxFileBytes} bytes")));
        var version = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(content));
        return new ConnectorEntry(file.Path, file.Name, version, _ => Task.FromResult(content));
    }
}
