using System.Buffers.Text;
using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Web;

namespace Copilot.Scenarios;

public sealed class FakeGitHub : IAsyncDisposable
{
    public const string AppId = "4242";
    public const long Installation = 77;
    public const string Owner = "acme";
    public const string Repo = "web";
    public const string InstallationToken = "ghs_fake_77";
    public const string PublicOwner = "octo";
    public const string PublicRepo = "public";
    public const string ClientSecret = "scenario-client-secret";
    public const string ClientId = "Iv1.scenario";
    public const string AppSlug = "copilot-scenario";
    public const string PatPrefix = "ghp_fake_";
    public const string ReadOnlyPat = "github_pat_fake_ro_";

    private readonly FakeHttpServer _server = new();
    private readonly ConcurrentDictionary<string, string?> _devices = new();
    private readonly ConcurrentDictionary<string, string> _refreshTokens = new();
    private readonly Lock _gate = new();
    private int _clock;
    private int _refreshes;
    private int _notModified;

    public RSA AppKey { get; } = RSA.Create(2048);

    public Dictionary<int, FakeGitHubPull> Pulls { get; } = [];

    public List<JsonObject> Reviews { get; } = [];

    public int MergeFailures { get; set; }

    public ManualResetEventSlim? MergeHold { get; set; }

    public string? ChecksHoldSha { get; set; }

    public ManualResetEventSlim? ChecksHold { get; set; }

    public ManualResetEventSlim ChecksAsked { get; } = new();

    public Uri BaseUri => _server.BaseUri;

    public FakeGitHub Start()
    {
        _server.Handler = Handle;
        _server.Start();
        return this;
    }

    public IEnumerable<KeyValuePair<string, string?>> Settings() =>
        [new("TasksGitHub:ApiUrl", BaseUri.ToString()), new("TasksGitHub:BaseUrl", BaseUri.ToString())];

    public void Authorize(string userCode, string login) => _devices["dc-" + userCode] = login;

    public int Refreshes => _refreshes;

    public int NotModified => _notModified;

    public FakeGitHubPull AddPull(int number, string title, string headRef, string sha, string body = "")
    {
        lock (_gate)
            return Pulls[number] = new FakeGitHubPull { Number = number, Title = title, HeadRef = headRef, HeadSha = sha, Body = body, UpdatedAt = Tick() };
    }

    public void MergeOnGitHub(int number, string login)
    {
        lock (_gate)
        {
            var pull = Pulls[number];
            (pull.State, pull.MergedAt, pull.MergedBy, pull.UpdatedAt) = ("closed", Tick(), login, Tick());
        }
    }

    public JsonObject PullJson(int number)
    {
        lock (_gate) return PullNode(Pulls[number]);
    }

    public JsonObject Envelope() => new()
    {
        ["installation"] = new JsonObject { ["id"] = Installation },
        ["repository"] = new JsonObject { ["name"] = Repo, ["owner"] = new JsonObject { ["login"] = Owner } },
    };

    private DateTimeOffset Tick() => new DateTimeOffset(2026, 12, 3, 8, 0, 0, TimeSpan.Zero).AddSeconds(++_clock);

    private FakeResponse Handle(HttpListenerRequest request)
    {
        var path = request.Url!.AbsolutePath.TrimEnd('/');
        var body = new StreamReader(request.InputStream, Encoding.UTF8).ReadToEnd();
        if (path.StartsWith("/login/", StringComparison.Ordinal)) return Login(path, HttpUtility.ParseQueryString(body));
        var bearer = request.Headers["Authorization"]?.Replace("Bearer ", "", StringComparison.Ordinal) ?? "";
        if (path.StartsWith("/app/installations/", StringComparison.Ordinal)) return IssueInstallationToken(bearer);
        if (path == "/app") return ValidJwt(bearer) ? Json(200, new JsonObject { ["slug"] = AppSlug }) : Json(401, new JsonObject { ["message"] = "Bad JWT" });
        if (path.StartsWith("/repos/", StringComparison.Ordinal) && path.EndsWith("/installation", StringComparison.Ordinal)) return RepoInstallation(path, bearer);
        if (bearer != InstallationToken && !Personal(bearer)) return Json(401, new JsonObject { ["message"] = "Bad credentials" });
        if (path == "/user") return Json(200, new JsonObject { ["login"] = LoginOf(bearer) });
        if (path == "/user/installations")
            return Json(200, new JsonObject { ["installations"] = new JsonArray(new JsonObject { ["id"] = Installation, ["account"] = new JsonObject { ["login"] = Owner } }) });
        if (path == $"/repos/{PublicOwner}/{PublicRepo}") return Json(200, RepoNode(PublicOwner, PublicRepo));
        var prefix = $"/repos/{Owner}/{Repo}";
        if (!path.StartsWith(prefix, StringComparison.Ordinal)) return Json(404, new JsonObject { ["message"] = "Not Found" });
        var page = int.TryParse(HttpUtility.ParseQueryString(request.Url.Query)["page"], out var p) ? p : 1;
        var rest = path[prefix.Length..];
        if (ChecksHoldSha is { } held && rest.StartsWith($"/commits/{held}/", StringComparison.Ordinal) && ChecksHold is { } checks) Hold(ChecksAsked, checks);
        FakeResponse reply;
        if (rest == "/pulls") lock (_gate) return PullList(HttpUtility.ParseQueryString(request.Url.Query), request.Headers["If-None-Match"], page);
        lock (_gate) reply = RepoRoute(request.HttpMethod, rest, request.Headers["Accept"] ?? "", bearer, body, page);
        if (request.HttpMethod == "PUT" && rest.EndsWith("/merge", StringComparison.Ordinal) && MergeHold is { } merge) Hold(null, merge);
        return reply;
    }

    private static void Hold(ManualResetEventSlim? arrived, ManualResetEventSlim release)
    {
        arrived?.Set();
        release.Wait(TimeSpan.FromSeconds(30));
    }

    private FakeResponse Login(string path, System.Collections.Specialized.NameValueCollection form)
    {
        if (form["client_id"] != ClientId) return Json(200, new JsonObject { ["error"] = "incorrect_client_credentials" });
        if (path == "/login/device/code")
        {
            var code = "UC" + _devices.Count;
            _devices.TryAdd("dc-" + code, null);
            return Json(200, new JsonObject { ["device_code"] = "dc-" + code, ["user_code"] = code, ["verification_uri"] = "https://github.com/login/device", ["interval"] = 0, ["expires_in"] = 900 });
        }
        if (form["grant_type"] == "refresh_token") return Refresh(form["refresh_token"] ?? "", form["client_secret"]);
        var device = form["device_code"] ?? "";
        return _devices.TryGetValue(device, out var login) && login is not null
            ? Tokens(login, "ghr_" + login)
            : Json(200, new JsonObject { ["error"] = "authorization_pending" });
    }

    private FakeResponse Refresh(string refreshToken, string? clientSecret)
    {
        if (clientSecret != ClientSecret || !_refreshTokens.TryRemove(refreshToken, out var login)) return Json(200, new JsonObject { ["error"] = "bad_refresh_token" });
        return Tokens(login, $"ghr_{login}_r{Interlocked.Increment(ref _refreshes)}");
    }

    private FakeResponse Tokens(string login, string refreshToken)
    {
        _refreshTokens[refreshToken] = login;
        return Json(200, new JsonObject { ["access_token"] = "ghu_" + login, ["expires_in"] = 28800, ["refresh_token"] = refreshToken, ["refresh_token_expires_in"] = 15897600 });
    }

    private FakeResponse IssueInstallationToken(string jwt) => ValidJwt(jwt)
        ? Json(201, new JsonObject { ["token"] = InstallationToken, ["expires_at"] = DateTimeOffset.UnixEpoch.AddYears(60).ToString("O") })
        : Json(401, new JsonObject { ["message"] = "A JSON web token could not be decoded" });

    private FakeResponse RepoInstallation(string path, string jwt)
    {
        if (!ValidJwt(jwt)) return Json(401, new JsonObject { ["message"] = "A JSON web token could not be decoded" });
        return path == $"/repos/{Owner}/{Repo}/installation"
            ? Json(200, new JsonObject { ["id"] = Installation, ["account"] = new JsonObject { ["login"] = Owner } })
            : Json(404, new JsonObject { ["message"] = "Not Found" });
    }

    private bool ValidJwt(string jwt)
    {
        var parts = jwt.Split('.');
        return parts.Length == 3 && AppKey.VerifyData(Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]), Base64Url.DecodeFromChars(parts[2]),
            HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1) && Encoding.UTF8.GetString(Base64Url.DecodeFromChars(parts[1])).Contains($"\"iss\":\"{AppId}\"", StringComparison.Ordinal);
    }

    private FakeResponse RepoRoute(string method, string rest, string accept, string bearer, string body, int page)
    {
        if (rest == "") return Json(200, RepoNode(Owner, Repo, bearer.StartsWith(ReadOnlyPat, StringComparison.Ordinal) ? false : null));
        if (rest.StartsWith("/commits/", StringComparison.Ordinal))
            return Json(200, new JsonObject { ["check_runs"] = new JsonArray(new JsonObject { ["status"] = "completed", ["conclusion"] = "success" }) });
        var segments = rest.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 2 || !int.TryParse(segments[1], out var number) || !Pulls.TryGetValue(number, out var pull))
            return Json(404, new JsonObject { ["message"] = "Not Found" });
        return (method, segments.Length > 2 ? segments[2] : "") switch
        {
            ("GET", "") when accept.Contains("diff", StringComparison.Ordinal) => Text($"diff --git a/src/a.cs b/src/a.cs\n+// PR {number}\n"),
            ("GET", "") => Json(200, PullNode(pull)),
            ("GET", "files") => Json(200, FilesPage(pull, page)),
            ("GET", "reviews") => Json(200, new JsonArray([.. Reviews.Where(r => (int)r["number"]! == number).Select(r => (JsonNode)r.DeepClone())])),
            ("POST", "reviews") => PostReview(number, bearer, body),
            ("PUT", "merge") => Merge(pull, bearer, body),
            _ => Json(404, new JsonObject { ["message"] = "Not Found" }),
        };
    }

    private FakeResponse PullList(System.Collections.Specialized.NameValueCollection query, string? ifNoneMatch, int page)
    {
        var all = query["state"] == "all";
        var pulls = Pulls.Values.Where(p => all || p.State == "open");
        var ordered = query["sort"] == "updated" ? pulls.OrderByDescending(p => p.UpdatedAt) : pulls.OrderBy(p => p.Number);
        var body = Encoding.UTF8.GetBytes(new JsonArray([.. ordered.Skip((page - 1) * 100).Take(100).Select(p => (JsonNode)PullNode(p))]).ToJsonString());
        var etag = $"\"{Convert.ToHexStringLower(SHA256.HashData(body))[..16]}\"";
        if (ifNoneMatch == etag)
        {
            Interlocked.Increment(ref _notModified);
            return new FakeResponse(304, [], "application/json", new Dictionary<string, string> { ["ETag"] = etag });
        }
        return new FakeResponse(200, body, "application/json", new Dictionary<string, string> { ["ETag"] = etag });
    }

    private FakeResponse PostReview(int number, string bearer, string body)
    {
        if (!Personal(bearer)) return Json(403, new JsonObject { ["message"] = "Resource not accessible by integration" });
        var id = 5000 + Reviews.Count;
        var request = JsonNode.Parse(body)!;
        Reviews.Add(new JsonObject
        {
            ["id"] = id, ["number"] = number, ["user"] = new JsonObject { ["login"] = LoginOf(bearer) }, ["body"] = request["body"]?.GetValue<string>() ?? "",
            ["state"] = request["event"]?.GetValue<string>() switch { "APPROVE" => "APPROVED", "REQUEST_CHANGES" => "CHANGES_REQUESTED", _ => "COMMENTED" },
            ["commit_id"] = request["commit_id"]?.GetValue<string>() ?? "", ["submitted_at"] = Tick().ToString("O"),
        });
        return Json(200, new JsonObject { ["id"] = id });
    }

    private FakeResponse Merge(FakeGitHubPull pull, string bearer, string body)
    {
        if (!Personal(bearer)) return Json(403, new JsonObject { ["message"] = "Resource not accessible by integration" });
        if (MergeFailures > 0 && MergeFailures-- > 0) return Json(502, new JsonObject { ["message"] = "Server Error" });
        var request = JsonNode.Parse(body)!;
        var method = request["merge_method"]?.GetValue<string>() ?? "merge";
        if (request["sha"]?.GetValue<string>() != pull.HeadSha)
            return Json(409, new JsonObject { ["message"] = "Head branch was modified. Review and try the merge again." });
        if (method == "rebase" || pull.State != "open") return Json(405, new JsonObject { ["message"] = "Pull Request is not mergeable" });
        (pull.State, pull.MergedAt, pull.MergedBy, pull.MergeMethod, pull.UpdatedAt) = ("closed", Tick(), LoginOf(bearer), method, Tick());
        return Json(200, new JsonObject { ["sha"] = "merge-" + pull.Number, ["merged"] = true, ["message"] = "Pull Request successfully merged" });
    }

    private JsonObject PullNode(FakeGitHubPull p) => new()
    {
        ["id"] = 100_000 + p.Number, ["number"] = p.Number, ["title"] = p.Title, ["body"] = p.Body, ["state"] = p.State, ["draft"] = p.Draft,
        ["mergeable"] = p.Mergeable, ["merged"] = p.MergedAt is not null, ["merged_at"] = p.MergedAt?.ToString("O"), ["closed_at"] = p.MergedAt?.ToString("O"),
        ["updated_at"] = p.UpdatedAt.ToString("O"), ["html_url"] = $"https://github.com/{Owner}/{Repo}/pull/{p.Number}",
        ["user"] = new JsonObject { ["login"] = p.Author }, ["merged_by"] = p.MergedBy is { } by ? new JsonObject { ["login"] = by } : null,
        ["head"] = new JsonObject { ["ref"] = p.HeadRef, ["sha"] = p.HeadSha }, ["base"] = new JsonObject { ["ref"] = "main" },
    };

    private static JsonArray FilesPage(FakeGitHubPull pull, int page) => new([.. Enumerable.Range((page - 1) * 100, Math.Max(0, Math.Min(100, pull.Files - (page - 1) * 100)))
        .Select(i => (JsonNode)new JsonObject { ["filename"] = i == 0 ? "src/a.cs" : $"src/f{i}.cs", ["status"] = "modified", ["additions"] = 1, ["deletions"] = 0 })]);

    private static JsonObject RepoNode(string owner, string name, bool? push = null) => new()
    {
        ["name"] = name, ["owner"] = new JsonObject { ["login"] = owner }, ["allow_merge_commit"] = true, ["allow_squash_merge"] = true, ["allow_rebase_merge"] = false,
        ["permissions"] = new JsonObject { ["pull"] = true, ["push"] = push ?? true },
    };

    private static bool Personal(string bearer) =>
        bearer.StartsWith("ghu_", StringComparison.Ordinal) || bearer.StartsWith(PatPrefix, StringComparison.Ordinal) || bearer.StartsWith(ReadOnlyPat, StringComparison.Ordinal);

    private static string LoginOf(string bearer) =>
        bearer.StartsWith(PatPrefix, StringComparison.Ordinal) ? bearer[PatPrefix.Length..]
        : bearer.StartsWith(ReadOnlyPat, StringComparison.Ordinal) ? bearer[ReadOnlyPat.Length..] : bearer["ghu_".Length..];

    private static FakeResponse Json(int status, JsonNode body) => new(status, Encoding.UTF8.GetBytes(body.ToJsonString()), "application/json");

    private static FakeResponse Text(string body) => new(200, Encoding.UTF8.GetBytes(body), "text/plain");

    public async ValueTask DisposeAsync()
    {
        await _server.DisposeAsync();
        AppKey.Dispose();
    }
}
