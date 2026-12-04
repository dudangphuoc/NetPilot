using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Modules.Tasks.Jira.Sync;

namespace Copilot.Modules.Tasks.Jira.Client;

public sealed class JiraClient(HttpClient http, string baseUrl, string authorization)
{
    private const int Attempts = 4;
    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(30);

    public async Task<string> MyselfAsync(CancellationToken ct)
    {
        var me = await SendAsync(HttpMethod.Get, "/rest/api/3/myself", null, ct) ?? throw Http(HttpStatusCode.NotFound, "GET /myself", "");
        return me.TryGetProperty("displayName", out var name) ? name.GetString() ?? "" : "";
    }

    public async Task<TimeZoneInfo?> TimeZoneAsync(CancellationToken ct)
    {
        var me = await SendAsync(HttpMethod.Get, "/rest/api/3/myself", null, ct);
        var id = me is { } m && m.TryGetProperty("timeZone", out var zone) && zone.ValueKind == JsonValueKind.String ? zone.GetString() : null;
        if (id is not { Length: > 0 }) return TimeZoneInfo.Utc;
        return TimeZoneInfo.TryFindSystemTimeZoneById(id, out var found) ? found : null;
    }

    public async Task<List<JiraProjectOption>> ProjectsAsync(int max, CancellationToken ct)
    {
        List<JiraProjectOption> all = [];
        for (var start = 0; all.Count < max; )
        {
            var page = await SendAsync(HttpMethod.Get, $"/rest/api/3/project/search?startAt={start}&maxResults=50&orderBy=key", null, ct)
                ?? throw Http(HttpStatusCode.NotFound, "GET /project/search", "");
            var values = page.TryGetProperty("values", out var list) && list.ValueKind == JsonValueKind.Array ? list.EnumerateArray().ToList() : [];
            all.AddRange(values.Select(v => new JiraProjectOption(JiraIssueParser.Text(v, "key") ?? "", JiraIssueParser.Text(v, "name") ?? ""))
                .Where(p => p.Key.Length > 0));
            start += values.Count;
            if (values.Count == 0 || page.TryGetProperty("isLast", out var last) && last.ValueKind == JsonValueKind.True) break;
        }
        return all.Count > max ? all[..max] : all;
    }

    public async Task<JiraSearchPage> SearchAsync(string jql, string? nextPageToken, IReadOnlyList<string> fields, int pageSize, CancellationToken ct)
    {
        var body = new JsonObject { ["jql"] = jql, ["maxResults"] = pageSize, ["fields"] = new JsonArray([.. fields.Select(f => (JsonNode?)f)]) };
        if (nextPageToken is not null) body["nextPageToken"] = nextPageToken;
        var page = await SendAsync(HttpMethod.Post, "/rest/api/3/search/jql", body, ct) ?? throw Http(HttpStatusCode.NotFound, "POST /search/jql", "");
        List<JsonElement> issues = page.TryGetProperty("issues", out var list) && list.ValueKind == JsonValueKind.Array ? [.. list.EnumerateArray()] : [];
        var token = page.TryGetProperty("nextPageToken", out var next) && next.ValueKind == JsonValueKind.String ? next.GetString() : null;
        var last = page.TryGetProperty("isLast", out var isLast) && isLast.ValueKind == JsonValueKind.True;
        return new JiraSearchPage(issues, last ? null : token);
    }

    public async Task<int> CountAsync(string jql, CancellationToken ct)
    {
        var reply = await SendAsync(HttpMethod.Post, "/rest/api/3/search/approximate-count", new JsonObject { ["jql"] = jql }, ct)
            ?? throw Http(HttpStatusCode.NotFound, "POST /search/approximate-count", "");
        return reply.TryGetProperty("count", out var count) && count.TryGetInt32(out var n) ? n : 0;
    }

    public Task<JsonElement?> GetIssueAsync(string idOrKey, IReadOnlyList<string> fields, CancellationToken ct) =>
        SendAsync(HttpMethod.Get, $"/rest/api/3/issue/{Uri.EscapeDataString(idOrKey)}?fields={Uri.EscapeDataString(string.Join(',', fields))}", null, ct);

    public async Task<(string Id, string Key)> CreateIssueAsync(JsonObject fields, CancellationToken ct)
    {
        var created = await SendAsync(HttpMethod.Post, "/rest/api/3/issue", new JsonObject { ["fields"] = fields }, ct)
            ?? throw Http(HttpStatusCode.NotFound, "POST /issue", "");
        return (created.GetProperty("id").GetString() ?? "", created.GetProperty("key").GetString() ?? "");
    }

    public async Task UpdateIssueAsync(string id, JsonObject fields, CancellationToken ct) =>
        _ = await SendAsync(HttpMethod.Put, $"/rest/api/3/issue/{Uri.EscapeDataString(id)}", new JsonObject { ["fields"] = fields }, ct)
            ?? throw Http(HttpStatusCode.NotFound, "PUT /issue", "");

    public async Task<List<JiraTransition>> TransitionsAsync(string id, CancellationToken ct)
    {
        var reply = await SendAsync(HttpMethod.Get, $"/rest/api/3/issue/{Uri.EscapeDataString(id)}/transitions", null, ct)
            ?? throw new NotFoundException("TASKS_JIRA_ISSUE_NOT_FOUND", "Jira no longer has this issue, or the service account cannot see it");
        if (!reply.TryGetProperty("transitions", out var list) || list.ValueKind != JsonValueKind.Array) return [];
        return [.. list.EnumerateArray().Select(Transition).Where(t => t.Id.Length > 0)];
    }

    public async Task TransitionAsync(string id, string transitionId, CancellationToken ct)
    {
        const string what = "POST /transitions";
        using var response = await RespondAsync(HttpMethod.Post, $"/rest/api/3/issue/{Uri.EscapeDataString(id)}/transitions",
            new JsonObject { ["transition"] = new JsonObject { ["id"] = transitionId } }, ct);
        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
        {
            var detail = JiraErrors.Summary(await response.Content.ReadAsStringAsync(ct));
            throw new PreconditionException("TASKS_JIRA_TRANSITION_REFUSED",
                $"Jira refused the transition ({(int)response.StatusCode}){(detail.Length > 0 ? ": " + detail : "")}");
        }
        _ = await ReadAsync(response, what, ct)
            ?? throw new NotFoundException("TASKS_JIRA_ISSUE_NOT_FOUND", "Jira no longer has this issue, or the service account cannot see it");
    }

    private static JiraTransition Transition(JsonElement t)
    {
        var to = JiraIssueParser.Obj(t, "to");
        var category = to is { } s && JiraIssueParser.Obj(s, "statusCategory") is { } c ? JiraIssueParser.Text(c, "key") : null;
        return new JiraTransition(JiraIssueParser.Text(t, "id") ?? "", JiraIssueParser.Text(t, "name") ?? "", to is { } n ? JiraIssueParser.Text(n, "name") ?? "" : "",
            JiraIssueParser.CategoryOf(category));
    }

    public Task<List<JiraComment>> CommentsAsync(string id, CancellationToken ct) =>
        PagesAsync($"/rest/api/3/issue/{Uri.EscapeDataString(id)}/comment", "comments", 100, JiraJournalParser.Comments, ct);

    public Task<List<JiraWorklog>> WorklogsAsync(string id, CancellationToken ct) =>
        PagesAsync($"/rest/api/3/issue/{Uri.EscapeDataString(id)}/worklog", "worklogs", 1000, JiraJournalParser.Worklogs, ct);

    public async Task<byte[]?> AttachmentAsync(string attachmentId, int maxBytes, CancellationToken ct)
    {
        var path = $"/rest/api/3/attachment/content/{Uri.EscapeDataString(attachmentId)}";
        var response = await RespondAsync(HttpMethod.Get, path, null, ct);
        for (var hop = 0; hop < 3 && (int)response.StatusCode is >= 300 and < 400 && response.Headers.Location is { } location; hop++)
        {
            var target = location.IsAbsoluteUri ? location : new Uri(new Uri(baseUrl), location);
            response.Dispose();
            if (target.Scheme != Uri.UriSchemeHttps && !target.AbsoluteUri.StartsWith(baseUrl, StringComparison.OrdinalIgnoreCase))
                throw new UnavailableException("TASKS_JIRA_HTTP", "Jira redirected an attachment download to an insecure address");
            using var next = new HttpRequestMessage(HttpMethod.Get, target);
            if (target.AbsoluteUri.StartsWith(baseUrl + "/", StringComparison.OrdinalIgnoreCase))
                next.Headers.Authorization = AuthenticationHeaderValue.Parse(authorization);
            response = await http.SendAsync(next, HttpCompletionOption.ResponseHeadersRead, ct);
        }
        using var owned = response;
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        if (!response.IsSuccessStatusCode) throw Http(response.StatusCode, "GET /attachment/content", await response.Content.ReadAsStringAsync(ct));
        if (response.Content.Headers.ContentLength > maxBytes) return null;
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > maxBytes) return null;
            buffer.Write(chunk, 0, read);
        }
        return buffer.ToArray();
    }

    public Task<JiraPosted> AddCommentAsync(string id, JsonObject adf, CancellationToken ct) =>
        PostedAsync($"/rest/api/3/issue/{Uri.EscapeDataString(id)}/comment", new JsonObject { ["body"] = adf }, ct);

    public async Task UpdateCommentAsync(string id, string commentId, JsonObject adf, CancellationToken ct) =>
        _ = await SendAsync(HttpMethod.Put, $"/rest/api/3/issue/{Uri.EscapeDataString(id)}/comment/{Uri.EscapeDataString(commentId)}",
            new JsonObject { ["body"] = adf }, ct);

    public async Task DeleteCommentAsync(string id, string commentId, CancellationToken ct) =>
        _ = await SendAsync(HttpMethod.Delete, $"/rest/api/3/issue/{Uri.EscapeDataString(id)}/comment/{Uri.EscapeDataString(commentId)}", null, ct);

    public Task<JiraPosted> AddWorklogAsync(string id, int seconds, DateTimeOffset startedAt, string note, CancellationToken ct)
    {
        var body = new JsonObject
        {
            ["timeSpentSeconds"] = seconds,
            ["started"] = startedAt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff", CultureInfo.InvariantCulture) + "+0000",
        };
        if (note.Trim().Length > 0) body["comment"] = JiraAdf.FromMarkdown(note);
        return PostedAsync($"/rest/api/3/issue/{Uri.EscapeDataString(id)}/worklog", body, ct);
    }

    private async Task<JiraPosted> PostedAsync(string path, JsonObject body, CancellationToken ct)
    {
        using var response = await RespondAsync(HttpMethod.Post, path, body, ct);
        if (JiraPosted.IsPermanent(response.StatusCode))
            return JiraPosted.Rejected((int)response.StatusCode, JiraErrors.Summary(await response.Content.ReadAsStringAsync(ct)));
        var created = await ReadAsync(response, "POST " + path, ct) ?? throw Http(HttpStatusCode.NotFound, "POST " + path, "");
        return created.TryGetProperty("id", out var id) && id.GetString() is { Length: > 0 } value
            ? JiraPosted.Created(value)
            : throw new UnavailableException("TASKS_JIRA_PAYLOAD", $"Jira did not return the id of what POST {path} created");
    }

    private async Task<List<T>> PagesAsync<T>(string path, string name, int size, Func<JsonElement, string, List<T>> parse, CancellationToken ct)
    {
        List<T> all = [];
        for (var start = 0; ; )
        {
            var page = await SendAsync(HttpMethod.Get, $"{path}?startAt={start}&maxResults={size}", null, ct) ?? throw Http(HttpStatusCode.NotFound, "GET " + path, "");
            var items = page.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array ? list.GetArrayLength() : 0;
            all.AddRange(parse(page, name));
            start += items;
            if (items == 0 || start >= JiraJournalParser.Total(page)) return all;
        }
    }

    private async Task<JsonElement?> SendAsync(HttpMethod method, string path, JsonObject? body, CancellationToken ct)
    {
        using var response = await RespondAsync(method, path, body, ct);
        return await ReadAsync(response, $"{method} {path.Split('?')[0]}", ct);
    }

    private async Task<HttpResponseMessage> RespondAsync(HttpMethod method, string path, JsonObject? body, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            using var request = new HttpRequestMessage(method, baseUrl + path);
            request.Headers.Authorization = AuthenticationHeaderValue.Parse(authorization);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            if (body is not null) request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
            var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (response.StatusCode is not (HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable) || attempt >= Attempts) return response;
            var wait = Wait(response, attempt);
            response.Dispose();
            await Task.Delay(wait, ct);
        }
    }

    private static async Task<JsonElement?> ReadAsync(HttpResponseMessage response, string what, CancellationToken ct)
    {
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        var text = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode) throw Http(response.StatusCode, what, text);
        if (text.Length == 0) return default(JsonElement);
        using var doc = JsonDocument.Parse(text);
        return doc.RootElement.Clone();
    }

    private static TimeSpan Wait(HttpResponseMessage response, int attempt)
    {
        var hinted = response.Headers.RetryAfter?.Delta;
        var wait = hinted is { } h && h > TimeSpan.Zero ? h : TimeSpan.FromSeconds(Math.Pow(2, attempt));
        return wait > MaxWait ? MaxWait : wait;
    }

    private static AppException Http(HttpStatusCode status, string what, string body)
    {
        var detail = JiraErrors.Summary(body);
        return status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
            ? new PreconditionException("TASKS_JIRA_AUTH",
                $"Jira refused {what} ({(int)status}){(detail.Length > 0 ? ": " + detail : "")}; check the e-mail, the API token and its permissions")
            : new UnavailableException("TASKS_JIRA_HTTP", $"Jira answered {(int)status} to {what}{(detail.Length > 0 ? ": " + detail : "")}");
    }
}
