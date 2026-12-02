using System.Formats.Tar;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Copilot.Cqrs;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Connectors.Git;

namespace Copilot.Scenarios;

public static partial class KnowledgeScenarios
{
    private const string GitSha = "0123456789abcdef0123456789abcdef01234567";
    private const string GitNextSha = "89abcdef0123456789abcdef0123456789abcdef";

    private static readonly ConnectorLimits GitLimits = new(100, 1 << 20, 1 << 22, 1 << 24, 1000, 10);

    private static readonly HashSet<string> GitExtensions = [".md", ".txt", ".csv", ".json", ".html", ".pdf", ".docx", ".xlsx", ".pptx"];

    private static IEnumerable<Scenario> GitConnectorScenarios(RunsFixture f)
    {
        yield return new("knowledge_connector_git_gitea_scan", GitGiteaScan);
        yield return new("knowledge_connector_git_rejects_unsafe_archive", GitUnsafeArchive);
        yield return new("knowledge_connector_git_archive_limits", GitArchiveLimits);
        yield return new("knowledge_connector_git_provider_requests", GitProviderRequests);
        yield return new("knowledge_connector_git_validates_config", GitValidatesConfig);
    }

    private static async Task<string?> GitGiteaScan()
    {
        var archive = FakeArchive.TarGz(("handbook-0123/README.md", "# Handbook"u8.ToArray()), ("handbook-0123/docs/a.md", "alpha"u8.ToArray()),
            ("handbook-0123/docs/sub/b.txt", "beta"u8.ToArray()), ("handbook-0123/docs/logo.png", [1, 2, 3]), ("handbook-0123/docsx/c.md", "gamma"u8.ToArray()));
        await using var server = new FakeHttpServer { Handler = r => GitGiteaReply(r, archive) }.Start();
        using var http = new HttpClient();
        var config = new Dictionary<string, string> { ["provider"] = "gitea", ["base_url"] = server.BaseUri.ToString(), ["repo"] = "acme/handbook" };
        var source = new GitConnectorSource();
        var all = new ConnectorScan();
        var everything = await GitDrainAsync(source, GitSession(http, config, "gitea-token-0123456789"), all);
        var problems = new List<string>();
        if (all.Cursor != GitSha) problems.Add($"cursor {all.Cursor}");
        if (string.Join(",", everything.Select(e => e.Id)) != "README.md,docs/a.md,docs/sub/b.txt,docsx/c.md") problems.Add("ids " + string.Join(",", everything.Select(e => e.Id)));
        var a = everything.FirstOrDefault(e => e.Id == "docs/a.md");
        if (a.Name != "a.md" || a.Version != "sha256:" + Convert.ToHexStringLower(SHA256.HashData("alpha"u8)) || a.Content is null || Encoding.UTF8.GetString(a.Content) != "alpha")
            problems.Add($"entry a {a.Name} {a.Version}");
        var docs = await GitDrainAsync(source, GitSession(http, new Dictionary<string, string>(config) { ["path"] = "/docs/" }, ""), new ConnectorScan());
        if (string.Join(",", docs.Select(e => e.Id)) != "docs/a.md,docs/sub/b.txt") problems.Add("path filter " + string.Join(",", docs.Select(e => e.Id)));
        var archivesBefore = server.Requests.Count(q => q.Contains("/archive/", StringComparison.Ordinal));
        var again = new ConnectorScan();
        var unchanged = await GitDrainAsync(source, GitSession(http, config, "", GitSha), again);
        if (!again.Unchanged || unchanged.Count != 0 || again.Cursor != GitSha) problems.Add("second scan not unchanged");
        if (server.Requests.Count(q => q.Contains("/archive/", StringComparison.Ordinal)) != archivesBefore) problems.Add("unchanged scan downloaded the archive");
        if (archivesBefore != 2) problems.Add($"archive requests {archivesBefore}");
        if (server.Headers.FirstOrDefault()?["Authorization"] != "token gitea-token-0123456789") problems.Add("gitea token header");
        return problems.Count == 0 ? null : string.Join("; ", problems);
    }

    private static FakeResponse GitGiteaReply(HttpListenerRequest r, byte[] archive) => r.RawUrl switch
    {
        "/api/v1/repos/acme/handbook/branches/main" => GitCommit(),
        "/api/v1/repos/acme/handbook/archive/" + GitSha + ".tar.gz" => new FakeResponse(200, archive, "application/gzip"),
        _ => new FakeResponse(404, []),
    };

    private static async Task<string?> GitUnsafeArchive()
    {
        var archive = GitHostileArchive();
        await using var server = new FakeHttpServer
        {
            Handler = r => r.RawUrl!.Contains("/archive/", StringComparison.Ordinal) ? new FakeResponse(200, archive) : GitCommit(),
        }.Start();
        using var http = new HttpClient();
        var config = new Dictionary<string, string> { ["provider"] = "gitea", ["base_url"] = server.BaseUri.ToString(), ["repo"] = "acme/handbook" };
        var entries = await GitDrainAsync(new GitConnectorSource(), GitSession(http, config, ""), new ConnectorScan());
        var problems = new List<string>();
        var ids = string.Join(",", entries.Select(e => e.Id));
        if (ids != "ok.md,dir/fine.md") problems.Add("yielded " + ids);
        foreach (var raw in new[] { "root/../evil.md", "/etc/x.md", "root/a\\..\\b.md", "root/a\0.md", "root//b.md", "root/./c.md", "root/", "single.md", "root/d.md/" })
            if (GitArchivePath.TryNormalize(raw, out _)) problems.Add("accepted " + raw.Replace("\0", "\\0", StringComparison.Ordinal));
        if (!GitArchivePath.TryNormalize("root/docs/a.md", out var normal) || normal != "docs/a.md") problems.Add("normal path " + normal);
        return problems.Count == 0 ? null : string.Join("; ", problems);
    }

    private static byte[] GitHostileArchive()
    {
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Fastest, leaveOpen: true))
        using (var tar = new TarWriter(gzip, TarEntryFormat.Pax, leaveOpen: true))
        {
            tar.WriteEntry(new PaxGlobalExtendedAttributesTarEntry(new Dictionary<string, string> { ["comment"] = GitSha }));
            tar.WriteEntry(new PaxTarEntry(TarEntryType.Directory, "root/"));
            foreach (var name in new[] { "root/../evil.md", "/etc/x.md", "root/a\\..\\b.md", "root//double.md", "root/./dot.md" })
                tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name) { DataStream = new MemoryStream("evil"u8.ToArray()) });
            tar.WriteEntry(new PaxTarEntry(TarEntryType.SymbolicLink, "root/link.md") { LinkName = "../../../etc/passwd" });
            tar.WriteEntry(new PaxTarEntry(TarEntryType.HardLink, "root/hard.md") { LinkName = "root/ok.md" });
            tar.WriteEntry(new PaxTarEntry(TarEntryType.Fifo, "root/fifo.md"));
            tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, "root/ok.md") { DataStream = new MemoryStream("ok"u8.ToArray()) });
            tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, "root/dir/fine.md") { DataStream = new MemoryStream("fine"u8.ToArray()) });
        }
        return output.ToArray();
    }

    private static async Task<string?> GitArchiveLimits()
    {
        var problems = new List<string>();
        var small = GitLimits with { MaxArchiveBytes = 16 * 1024, MaxExpandedBytes = 256 * 1024, MaxArchiveEntries = 10, MaxFileBytes = 1024, MaxListed = 3 };
        var noise = FakeArchive.TarGz(("root/noise.md", RandomNumberGenerator.GetBytes(64 * 1024)));
        await GitExpectLimitAsync(problems, "compressed (content-length)", () => GitScanArchiveAsync(noise, small));
        await GitExpectLimitAsync(problems, "compressed (stream)", () => GitReadAllAsync(noise, small));
        var bomb = FakeArchive.TarGz(("root/bomb.md", new byte[1024 * 1024]));
        if (bomb.Length > small.MaxArchiveBytes) problems.Add($"bomb fixture too large: {bomb.Length}");
        await GitExpectLimitAsync(problems, "expanded", () => GitScanArchiveAsync(bomb, small));
        var many = FakeArchive.TarGz([.. Enumerable.Range(0, 30).Select(i => ($"root/f{i}.png", new byte[] { 1 }))]);
        await GitExpectLimitAsync(problems, "entries", () => GitScanArchiveAsync(many, small));
        var big = await GitScanArchiveAsync(FakeArchive.TarGz(("root/big.md", new byte[2048]), ("root/small.md", "s"u8.ToArray())), small);
        if (big.Count != 2 || big[0].Content is not null || !big[0].Error.StartsWith("KNOWLEDGE_CONNECTOR_LIMIT:", StringComparison.Ordinal) || big[1].Content is null)
            problems.Add("oversized file " + string.Join(",", big.Select(b => $"{b.Id}:{b.Error}")));
        var scan = new ConnectorScan();
        var listed = await GitScanArchiveAsync(FakeArchive.TarGz([.. Enumerable.Range(0, 5).Select(i => ($"root/n{i}.md", "n"u8.ToArray()))]), small, scan);
        if (listed.Count != 3 || !scan.Truncated) problems.Add($"max listed {listed.Count} truncated={scan.Truncated}");
        await GitExpectAsync(problems, "not gzip", "KNOWLEDGE_CONNECTOR_SOURCE:", () => GitScanArchiveAsync("not a tarball"u8.ToArray(), small));
        return problems.Count == 0 ? null : string.Join("; ", problems);
    }

    private static async Task<List<(string Id, string Name, string Version, byte[]? Content, string Error)>> GitScanArchiveAsync(byte[] archive,
        ConnectorLimits limits, ConnectorScan? scan = null)
    {
        await using var server = new FakeHttpServer
        {
            Handler = r => r.RawUrl!.Contains("/archive/", StringComparison.Ordinal) ? new FakeResponse(200, archive) : GitCommit(),
        }.Start();
        using var http = new HttpClient();
        var config = new Dictionary<string, string> { ["provider"] = "gitea", ["base_url"] = server.BaseUri.ToString(), ["repo"] = "acme/handbook" };
        return await GitDrainAsync(new GitConnectorSource(), GitSession(http, config, "") with { Limits = limits }, scan ?? new ConnectorScan());
    }

    private static async Task<int> GitReadAllAsync(byte[] archive, ConnectorLimits limits)
    {
        await using var reader = new GitArchiveReader(new MemoryStream(archive), limits, _ => true);
        var n = 0;
        while (await reader.NextAsync(CancellationToken.None) is not null) n++;
        return n;
    }

    private static Task GitExpectLimitAsync(List<string> problems, string what, Func<Task> body) =>
        GitExpectAsync(problems, what, "KNOWLEDGE_CONNECTOR_LIMIT:", body);

    private static async Task GitExpectAsync(List<string> problems, string what, string prefix, Func<Task> body)
    {
        var error = await GitErrorAsync(body);
        if (!error.StartsWith(prefix, StringComparison.Ordinal)) problems.Add($"{what}: expected {prefix} got '{error}'");
    }

    private static async Task<string> GitErrorAsync(Func<Task> body)
    {
        try
        {
            await body();
            return "";
        }
        catch (Exception e)
        {
            return e.Message;
        }
    }

    private static async Task<string?> GitProviderRequests()
    {
        var problems = new List<string>();
        var archive = FakeArchive.TarGz(("octo-docs-0123/guide.md", "guide"u8.ToArray()));
        await GitCheckGitHubAsync(problems, archive);
        await GitCheckGitLabAsync(problems, archive);
        return problems.Count == 0 ? null : string.Join("; ", problems);
    }

    private static async Task GitCheckGitHubAsync(List<string> problems, byte[] archive)
    {
        const string token = "ghp_secret_github_token_0123";
        await using var server = new FakeHttpServer();
        server.Handler = r => r.RawUrl switch
        {
            "/api/v3/repos/octo/docs/commits/release/v1" when r.Headers["Accept"] == "application/vnd.github.sha" =>
                new FakeResponse(200, Encoding.UTF8.GetBytes(GitNextSha), "application/vnd.github.sha"),
            "/api/v3/repos/octo/docs/tarball/" + GitNextSha => new FakeResponse(302, [], "text/plain",
                new Dictionary<string, string> { ["Location"] = server.BaseUri + "codeload/octo/docs/legacy.tar.gz/" + GitNextSha }),
            "/codeload/octo/docs/legacy.tar.gz/" + GitNextSha => new FakeResponse(200, archive, "application/x-gzip"),
            _ => new FakeResponse(404, []),
        };
        server.Start();
        using var http = new HttpClient();
        var config = new Dictionary<string, string>
        {
            ["provider"] = "github", ["base_url"] = server.BaseUri + "api/v3/", ["repo"] = "octo/docs", ["branch"] = "release/v1",
        };
        var scan = new ConnectorScan();
        var entries = await GitDrainAsync(new GitConnectorSource(), GitSession(http, config, token), scan);
        if (entries.Count != 1 || entries[0].Id != "guide.md" || scan.Cursor != GitNextSha) problems.Add($"github entries {entries.Count} cursor {scan.Cursor}");
        var auth = server.Headers.Select(h => h["Authorization"]).ToList();
        if (auth.Count != 3 || auth[0] != "Bearer " + token || auth[1] != "Bearer " + token) problems.Add("github token header " + string.Join("|", auth.Select(a => a is null ? "-" : "set")));
        if (auth.Count == 3 && auth[2] is not null) problems.Add("github token followed the redirect");
    }

    private static async Task GitCheckGitLabAsync(List<string> problems, byte[] archive)
    {
        const string token = "glpat-secret-gitlab-token-0123";
        const string project = "/api/v4/projects/group%2Fsub%2Frepo/repository/";
        var deny = false;
        await using var server = new FakeHttpServer
        {
            Handler = r => deny ? new FakeResponse(401, "{\"message\":\"401 Unauthorized\"}"u8.ToArray(), "application/json") : r.RawUrl switch
            {
                project + "branches/main" when r.Headers["Authorization"] == "Bearer " + token => GitCommit(),
                project + "archive.tar.gz?sha=" + GitSha when r.Headers["Authorization"] == "Bearer " + token => new FakeResponse(200, archive, "application/gzip"),
                _ => new FakeResponse(404, []),
            },
        }.Start();
        using var http = new HttpClient();
        var config = new Dictionary<string, string> { ["provider"] = "gitlab", ["base_url"] = server.BaseUri.ToString(), ["repo"] = "group/sub/repo" };
        var scan = new ConnectorScan();
        var entries = await GitDrainAsync(new GitConnectorSource(), GitSession(http, config, token), scan);
        if (entries.Count != 1 || scan.Cursor != GitSha) problems.Add($"gitlab entries {entries.Count} requests {string.Join(" ", server.Requests)}");
        if (server.Headers.Any(h => h["PRIVATE-TOKEN"] is not null)) problems.Add("gitlab sent PRIVATE-TOKEN");
        deny = true;
        var error = await GitErrorAsync(() => GitDrainAsync(new GitConnectorSource(), GitSession(http, config, token), new ConnectorScan()));
        if (error != "KNOWLEDGE_CONNECTOR_SOURCE: gitlab returned 401") problems.Add("gitlab 401 message: " + error.Replace(token, "<token>", StringComparison.Ordinal));
        var badToken = await GitErrorAsync(() => GitDrainAsync(new GitConnectorSource(), GitSession(http, config, "abc\r\nX-Evil: 1"), new ConnectorScan()));
        if (!badToken.StartsWith("KNOWLEDGE_CONNECTOR_SOURCE:", StringComparison.Ordinal) || badToken.Contains("Evil", StringComparison.Ordinal)) problems.Add("bad token: " + badToken);
    }

    private static Task<string?> GitValidatesConfig()
    {
        var source = new GitConnectorSource();
        var problems = new List<string>();
        var bad = new Dictionary<string, Dictionary<string, string>>
        {
            ["unknown key"] = new() { ["provider"] = "github", ["repo"] = "a/b", ["token"] = "x" },
            ["provider"] = new() { ["provider"] = "svn", ["repo"] = "a/b" },
            ["gitea base"] = new() { ["provider"] = "gitea", ["repo"] = "a/b" },
            ["userinfo"] = new() { ["provider"] = "gitea", ["base_url"] = "https://u:p@git.example.com", ["repo"] = "a/b" },
            ["github nested"] = new() { ["provider"] = "github", ["repo"] = "a/b/c" },
            ["repo dots"] = new() { ["provider"] = "gitlab", ["repo"] = "a/../b" },
            ["branch"] = new() { ["provider"] = "github", ["repo"] = "a/b", ["branch"] = "a..b" },
            ["path"] = new() { ["provider"] = "github", ["repo"] = "a/b", ["path"] = "docs/../.." },
            ["extensions"] = new() { ["provider"] = "github", ["repo"] = "a/b", ["extensions"] = ".md,.exe" },
        };
        foreach (var (name, config) in bad)
        {
            try { source.Validate(config, false); problems.Add("accepted " + name); }
            catch (InvalidArgumentException e) when (e.Reason == "VALIDATION_FAILED") { }
        }
        source.Validate(new Dictionary<string, string> { ["provider"] = "gitlab", ["repo"] = "g/s/r", ["branch"] = "feature/x", ["path"] = "docs", ["extensions"] = ".md, .PDF" }, false);
        var github = source.Endpoints(new Dictionary<string, string> { ["provider"] = "github", ["repo"] = "a/b" });
        if (github.Count != 1 || github[0] != new Uri("https://api.github.com")) problems.Add("github default endpoint " + string.Join(",", github));
        return Task.FromResult<string?>(problems.Count == 0 ? null : string.Join("; ", problems));
    }

    private static ConnectorSession GitSession(HttpClient http, Dictionary<string, string> config, string secret, string cursor = "") =>
        new(Guid.NewGuid(), Guid.NewGuid(), config, secret, cursor, new Dictionary<string, string>(), GitExtensions, http, GitLimits);

    private static FakeResponse GitCommit() => new(200, Encoding.UTF8.GetBytes("{\"name\":\"main\",\"commit\":{\"id\":\"" + GitSha + "\"}}"), "application/json");

    private static async Task<List<(string Id, string Name, string Version, byte[]? Content, string Error)>> GitDrainAsync(IConnectorSource source,
        ConnectorSession session, ConnectorScan scan)
    {
        var result = new List<(string, string, string, byte[]?, string)>();
        await foreach (var entry in source.ScanAsync(session, scan, CancellationToken.None))
        {
            try { result.Add((entry.ExternalId, entry.Name, entry.Version, await entry.ReadAsync(CancellationToken.None), "")); }
            catch (InvalidOperationException e) { result.Add((entry.ExternalId, entry.Name, entry.Version, null, e.Message)); }
        }
        return result;
    }
}
