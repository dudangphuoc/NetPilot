using System.Text.Json;

namespace Copilot.Modules.Tasks.GitHub.Api;

public sealed class GitHubClient(GitHubHttp http)
{
    public const int MaxPages = 5;

    public async Task<GitHubRepoInfo> RepoAsync(string token, string owner, string name, CancellationToken ct)
    {
        using var doc = await http.GetJsonAsync(Repo(owner, name), token, ct);
        var r = doc.RootElement;
        string[] methods = [.. new[] { ("merge", "allow_merge_commit"), ("squash", "allow_squash_merge"), ("rebase", "allow_rebase_merge") }
            .Where(m => GitHubJson.Bool(r, m.Item2) != false).Select(m => m.Item1)];
        return new(GitHubJson.Str(GitHubJson.Obj(r, "owner"), "login") ?? owner, GitHubJson.Str(r, "name") ?? name, methods,
            GitHubJson.Bool(GitHubJson.Obj(r, "permissions"), "push"));
    }

    public async Task<List<GitHubPull>> OpenPullsAsync(string token, string owner, string name, CancellationToken ct)
    {
        List<GitHubPull> pulls = [];
        for (var page = 1; page <= MaxPages; page++)
        {
            using var doc = await http.GetJsonAsync($"{Repo(owner, name)}/pulls?state=open&per_page=100&page={page}", token, ct);
            var count = doc.RootElement.GetArrayLength();
            pulls.AddRange(doc.RootElement.EnumerateArray().Select(GitHubJson.Pull));
            if (count < 100) break;
        }
        return pulls;
    }

    public async Task<(List<GitHubPull>? Pulls, string? ETag)> PullsUpdatedSinceAsync(string token, string owner, string name, DateTimeOffset since,
        string? etag, CancellationToken ct)
    {
        var path = $"{Repo(owner, name)}/pulls?state=all&sort=updated&direction=desc&per_page=100";
        var (first, tag) = await http.GetJsonIfChangedAsync($"{path}&page=1", token, etag, ct);
        if (first is null) return (null, tag);
        List<GitHubPull> pulls = [];
        var more = Take(first, pulls, since);
        first.Dispose();
        for (var page = 2; more && page <= MaxPages; page++)
        {
            using var doc = await http.GetJsonAsync($"{path}&page={page}", token, ct);
            more = Take(doc, pulls, since);
        }
        return (pulls, tag);
    }

    private static bool Take(JsonDocument doc, List<GitHubPull> pulls, DateTimeOffset since)
    {
        foreach (var pull in doc.RootElement.EnumerateArray().Select(GitHubJson.Pull))
        {
            if (pull.UpdatedAt < since) return false;
            pulls.Add(pull);
        }
        return doc.RootElement.GetArrayLength() == 100;
    }

    public async Task<GitHubPull> PullAsync(string token, string owner, string name, int number, CancellationToken ct)
    {
        using var doc = await http.GetJsonAsync($"{Repo(owner, name)}/pulls/{number}", token, ct);
        return GitHubJson.Pull(doc.RootElement);
    }

    public async Task<(List<GitHubFile> Files, bool Truncated)> FilesAsync(string token, string owner, string name, int number, CancellationToken ct)
    {
        List<GitHubFile> files = [];
        for (var page = 1; page <= MaxPages; page++)
        {
            using var doc = await http.GetJsonAsync($"{Repo(owner, name)}/pulls/{number}/files?per_page=100&page={page}", token, ct);
            var count = doc.RootElement.GetArrayLength();
            files.AddRange(doc.RootElement.EnumerateArray().Select(f => new GitHubFile(GitHubJson.Str(f, "filename") ?? "", GitHubJson.Str(f, "status") ?? "",
                (int)(GitHubJson.Long(f, "additions") ?? 0), (int)(GitHubJson.Long(f, "deletions") ?? 0))));
            if (count < 100) return (files, false);
        }
        return (files, true);
    }

    public async Task<long?> RepoInstallationAsync(string jwt, string owner, string name, CancellationToken ct)
    {
        using var doc = await http.GetJsonAsync($"{Repo(owner, name)}/installation", jwt, ct);
        return GitHubJson.Long(doc.RootElement, "id");
    }

    public Task<(string Text, bool Truncated)> DiffAsync(string token, string owner, string name, int number, int maxBytes, CancellationToken ct) =>
        http.GetTextAsync($"{Repo(owner, name)}/pulls/{number}", token, "application/vnd.github.diff", maxBytes, ct);

    public async Task<List<GitHubReview>> ReviewsAsync(string token, string owner, string name, int number, CancellationToken ct)
    {
        using var doc = await http.GetJsonAsync($"{Repo(owner, name)}/pulls/{number}/reviews?per_page=100", token, ct);
        return [.. doc.RootElement.EnumerateArray().Select(GitHubJson.Review).OfType<GitHubReview>()];
    }

    public async Task<string> ChecksAsync(string token, string owner, string name, string sha, CancellationToken ct)
    {
        using var doc = await http.GetJsonAsync($"{Repo(owner, name)}/commits/{Uri.EscapeDataString(sha)}/check-runs?per_page=100", token, ct);
        return GitHubJson.Checks(doc.RootElement.TryGetProperty("check_runs", out var runs) ? runs : default);
    }

    public async Task<string> MergeAsync(string userToken, string owner, string name, int number, string method, string sha, CancellationToken ct)
    {
        var body = GitHubJson.Write(w =>
        {
            w.WriteString("merge_method", method);
            w.WriteString("sha", sha);
        });
        using var doc = await http.SendJsonAsync(HttpMethod.Put, $"{Repo(owner, name)}/pulls/{number}/merge", userToken, body, ct);
        return GitHubJson.Str(doc.RootElement, "sha") ?? "";
    }

    public async Task<long> PostReviewAsync(string userToken, string owner, string name, int number, string sha, string verdict, string markdown,
        CancellationToken ct)
    {
        var body = GitHubJson.Write(w =>
        {
            w.WriteString("commit_id", sha);
            w.WriteString("event", verdict switch { "approve" => "APPROVE", "changes" => "REQUEST_CHANGES", _ => "COMMENT" });
            w.WriteString("body", markdown);
        });
        using var doc = await http.SendJsonAsync(HttpMethod.Post, $"{Repo(owner, name)}/pulls/{number}/reviews", userToken, body, ct);
        return GitHubJson.Long(doc.RootElement, "id") ?? 0;
    }

    public async Task<string> UserLoginAsync(string userToken, CancellationToken ct)
    {
        using var doc = await http.GetJsonAsync("user", userToken, ct);
        return GitHubJson.Str(doc.RootElement, "login") ?? throw new GitHubApiException(System.Net.HttpStatusCode.BadGateway, "no login in /user");
    }

    public async Task<string> AppNameAsync(string jwt, CancellationToken ct)
    {
        using var doc = await http.GetJsonAsync("app", jwt, ct);
        return GitHubJson.Str(doc.RootElement, "slug") ?? GitHubJson.Str(doc.RootElement, "name") ?? "";
    }

    public async Task<List<GitHubInstallation>> UserInstallationsAsync(string userToken, CancellationToken ct)
    {
        using var doc = await http.GetJsonAsync("user/installations?per_page=100", userToken, ct);
        var list = doc.RootElement.TryGetProperty("installations", out var items) ? items : default;
        return list.ValueKind != JsonValueKind.Array ? []
            : [.. list.EnumerateArray().Select(i => new GitHubInstallation(GitHubJson.Long(i, "id") ?? 0, GitHubJson.Str(GitHubJson.Obj(i, "account"), "login") ?? ""))];
    }

    public async Task<(string Token, DateTimeOffset ExpiresAt)> InstallationTokenAsync(string jwt, long installationId, CancellationToken ct)
    {
        using var doc = await http.SendJsonAsync(HttpMethod.Post, $"app/installations/{installationId}/access_tokens", jwt, "{}", ct);
        var r = doc.RootElement;
        return (GitHubJson.Str(r, "token") ?? throw new GitHubApiException(System.Net.HttpStatusCode.BadGateway, "no installation token"),
            GitHubJson.Time(r, "expires_at") ?? DateTimeOffset.UnixEpoch);
    }

    private static string Repo(string owner, string name) => $"repos/{Uri.EscapeDataString(owner)}/{Uri.EscapeDataString(name)}";
}
