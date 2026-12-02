using System.Text.Json;
using System.Text.RegularExpressions;

namespace Copilot.Modules.Knowledge.Connectors.Git;

public static partial class GitRequests
{
    private const long MaxHeadBytes = 1024 * 1024;

    public static Uri HeadUri(GitConfig c) => c.Provider switch
    {
        GitConfig.GitHub => new($"{c.BaseUrl}/repos/{Repo(c)}/commits/{Branch(c)}"),
        GitConfig.GitLab => new($"{c.BaseUrl}/api/v4/projects/{Uri.EscapeDataString(c.Repo)}/repository/branches/{Uri.EscapeDataString(c.Branch)}"),
        _ => new($"{c.BaseUrl}/api/v1/repos/{Repo(c)}/branches/{Branch(c)}"),
    };

    public static Uri ArchiveUri(GitConfig c, string sha) => c.Provider switch
    {
        GitConfig.GitHub => new($"{c.BaseUrl}/repos/{Repo(c)}/tarball/{sha}"),
        GitConfig.GitLab => new($"{c.BaseUrl}/api/v4/projects/{Uri.EscapeDataString(c.Repo)}/repository/archive.tar.gz?sha={sha}"),
        _ => new($"{c.BaseUrl}/api/v1/repos/{Repo(c)}/archive/{sha}.tar.gz"),
    };

    public static HttpRequestMessage Create(GitConfig c, Uri uri, string token, bool head)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, uri);
        if (head && c.Provider == GitConfig.GitHub) request.Headers.TryAddWithoutValidation("Accept", "application/vnd.github.sha");
        if (token.Length == 0) return request;
        var (name, value) = c.Provider switch
        {
            GitConfig.GitHub => ("Authorization", "Bearer " + token),
            GitConfig.GitLab => ("Authorization", "Bearer " + token),
            _ => ("Authorization", "token " + token),
        };
        request.Headers.TryAddWithoutValidation(name, value);
        return request;
    }

    public static string Token(string secret)
    {
        var token = secret.Trim();
        return token.All(ch => ch is > ' ' and < '\u007f') ? token
            : throw new InvalidOperationException("KNOWLEDGE_CONNECTOR_SOURCE: the token contains characters that cannot be sent in a header");
    }

    public static void EnsureSuccess(GitConfig c, HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"KNOWLEDGE_CONNECTOR_SOURCE: {c.Provider} returned {(int)response.StatusCode}");
    }

    public static async Task<string> ReadHeadAsync(GitConfig c, HttpResponseMessage response, CancellationToken ct)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        var body = await ConnectorIo.ReadAllAsync(stream, MaxHeadBytes, ct);
        var sha = c.Provider == GitConfig.GitHub ? System.Text.Encoding.UTF8.GetString(body).Trim() : CommitId(body);
        return Sha().IsMatch(sha) ? sha.ToLowerInvariant()
            : throw new InvalidOperationException($"KNOWLEDGE_CONNECTOR_SOURCE: {c.Provider} returned no commit for the branch");
    }

    private static string CommitId(byte[] body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.ValueKind == JsonValueKind.Object
                   && doc.RootElement.TryGetProperty("commit", out var commit) && commit.ValueKind == JsonValueKind.Object
                   && commit.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String
                ? id.GetString() ?? ""
                : "";
        }
        catch (JsonException)
        {
            return "";
        }
    }

    private static string Repo(GitConfig c) => string.Join('/', c.RepoSegments.Select(Uri.EscapeDataString));

    private static string Branch(GitConfig c) => string.Join('/', c.Branch.Split('/').Select(Uri.EscapeDataString));

    [GeneratedRegex("^[0-9a-fA-F]{40}([0-9a-fA-F]{24})?$")]
    private static partial Regex Sha();
}
