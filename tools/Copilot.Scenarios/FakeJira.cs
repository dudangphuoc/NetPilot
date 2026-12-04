using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Copilot.Scenarios;

public sealed class FakeJira : IAsyncDisposable
{
    public const string StoryPoints = "customfield_10016";
    public const int MaxComment = 32_767;
    private const int PageSize = 2;
    private readonly FakeHttpServer server = new();
    private readonly object gate = new();
    private DateTimeOffset clock = new(2026, 11, 1, 8, 0, 0, TimeSpan.Zero);
    private int nextId = 10000;

    public string Email { get; } = "bot@copilot.local";
    public string Token { get; set; } = "jira-token-scenario-0123456789";
    public string BaseUrl => server.BaseUri.ToString().TrimEnd('/');
    public ConcurrentDictionary<string, Issue> Issues { get; } = new();
    public ConcurrentQueue<string> Writes { get; } = new();
    public int Throttle { get; set; }
    public bool TimeTracking { get; set; } = true;
    public ConcurrentQueue<string> Requests => server.Requests;

    public Action<Issue>? AfterUpdate { get; set; }

    public Action<Issue>? AfterCreate { get; set; }

    public string? RefuseTransition { get; set; }

    public bool HonorUpdated { get; set; }

    public ConcurrentQueue<string> Queries { get; } = new();

    public ConcurrentQueue<string> Downloads { get; } = new();

    public void Advance(int minutes)
    {
        lock (gate) clock = clock.AddMinutes(minutes);
    }

    public FakeJira Start()
    {
        server.Handler = Handle;
        server.Start();
        return this;
    }

    public Issue Add(string project, string summary, Action<Issue>? edit = null)
    {
        lock (gate)
        {
            var number = Issues.Values.Where(i => i.Project == project).Select(i => int.Parse(i.Key[(i.Key.LastIndexOf('-') + 1)..], CultureInfo.InvariantCulture))
                .DefaultIfEmpty(0).Max() + 1;
            var issue = new Issue { Id = (nextId++).ToString(CultureInfo.InvariantCulture), Key = $"{project}-{number}", Project = project, Summary = summary };
            issue.Created = issue.Updated = Tick();
            edit?.Invoke(issue);
            Issues[issue.Id] = issue;
            return issue;
        }
    }

    public void Edit(string key, Action<Issue> edit)
    {
        lock (gate)
        {
            var issue = Issues.Values.Single(i => i.Key == key);
            edit(issue);
            issue.Updated = Tick();
        }
    }

    public Issue Get(string key) => Issues.Values.Single(i => i.Key == key);

    public void Comment(string key, string account, string text) =>
        Edit(key, i => i.Comments.Add(new JsonObject
        {
            ["id"] = (nextId++).ToString(CultureInfo.InvariantCulture), ["author"] = Person(account), ["body"] = Issue.Adf(text), ["created"] = Issue.Stamp(clock),
            ["updated"] = Issue.Stamp(clock),
        }));

    public void EditComment(string key, string commentId, string text) =>
        Edit(key, i =>
        {
            var comment = i.Comments.Single(c => c["id"]!.GetValue<string>() == commentId);
            comment["body"] = Issue.Adf(text);
            comment["updated"] = Issue.Stamp(Tick());
        });

    public void DeleteComment(string key, string commentId) => Edit(key, i => i.Comments.RemoveAll(c => c["id"]!.GetValue<string>() == commentId));

    public string Attach(string key, string name, string mediaType, byte[] content)
    {
        var id = "";
        Edit(key, i =>
        {
            id = (nextId++).ToString(CultureInfo.InvariantCulture);
            i.Attachments.Add(new Attachment(id, name, mediaType, content));
        });
        return id;
    }

    public void Worklog(string key, string account, int seconds, string? note = null) =>
        Edit(key, i => i.Worklogs.Add(new JsonObject
        {
            ["id"] = (nextId++).ToString(CultureInfo.InvariantCulture), ["author"] = Person(account), ["timeSpentSeconds"] = seconds,
            ["started"] = Issue.Stamp(clock), ["comment"] = note is null ? null : Issue.Adf(note),
        }));

    public void Move(string key, string to)
    {
        lock (gate)
        {
            var issue = Get(key);
            issue.Updated = Tick();
            issue.Record(issue.Updated, to);
        }
    }

    private static FakeResponse Statuses()
    {
        var all = new[] { ("To Do", "new"), ("In Progress", "indeterminate"), ("Review", "indeterminate"), ("Done", "done") };
        var list = new JsonArray([.. all.Select(s => (JsonNode?)new JsonObject { ["name"] = s.Item1, ["statusCategory"] = new JsonObject { ["key"] = s.Item2 } })]);
        return new FakeResponse(200, Encoding.UTF8.GetBytes(list.ToJsonString()), "application/json");
    }

    private static JsonObject Person(string account) => new() { ["accountId"] = account, ["displayName"] = "Person " + account };

    public ValueTask DisposeAsync() => server.DisposeAsync();

    private DateTimeOffset Tick() => clock = clock.AddMinutes(1);

    private FakeResponse Handle(HttpListenerRequest request)
    {
        var expected = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(Email + ":" + Token));
        if (request.Headers["Authorization"] != expected) return Json(401, new JsonObject { ["errorMessages"] = new JsonArray((JsonNode)"Unauthorized") });
        var path = request.Url!.AbsolutePath;
        var body = new StreamReader(request.InputStream, Encoding.UTF8).ReadToEnd();
        if (request.HttpMethod != "GET") Writes.Enqueue($"{request.HttpMethod} {path} {body}");
        lock (gate) return Route(request.HttpMethod, path, body) ?? Journal(request.HttpMethod, path, body, request.QueryString) ?? Json(404, new JsonObject());
    }

    private FakeResponse? Journal(string method, string path, string body, System.Collections.Specialized.NameValueCollection query)
    {
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var start = int.TryParse(query["startAt"], out var a) ? a : 0;
        var size = int.TryParse(query["maxResults"], out var m) ? m : 50;
        return (method, parts) switch
        {
            ("GET", [_, _, _, "issue", var id, "comment"]) => Find(id) is { } i ? Json(200, Issue.Page(i.Comments, "comments", start, size)) : null,
            ("GET", [_, _, _, "issue", var id, "worklog"]) => Find(id) is { } i ? Json(200, Issue.Page(i.Worklogs, "worklogs", start, size)) : null,
            ("POST", [_, _, _, "issue", var id, "comment"]) when Find(id) is not null && TextLength(JsonNode.Parse(body)) > MaxComment =>
                Json(400, new JsonObject { ["errors"] = new JsonObject { ["comment"] = $"Comment must be less than {MaxComment} characters." } }),
            ("POST", [_, _, _, "issue", var id, "worklog"]) when Find(id) is not null && !TimeTracking =>
                Json(400, new JsonObject { ["errorMessages"] = new JsonArray((JsonNode)"Time Tracking is disabled.") }),
            ("POST", [_, _, _, "issue", var id, "comment"]) => Find(id) is { } i ? Added(i, i.Comments, JsonNode.Parse(body)!.AsObject()) : null,
            ("POST", [_, _, _, "issue", var id, "worklog"]) => Find(id) is { } i ? Added(i, i.Worklogs, JsonNode.Parse(body)!.AsObject()) : null,
            ("PUT", [_, _, _, "issue", var id, "comment", var cid]) => Find(id) is { } i ? Replaced(i, cid, JsonNode.Parse(body)!["body"]) : null,
            ("DELETE", [_, _, _, "issue", var id, "comment", var cid]) =>
                Find(id) is { } i && i.Comments.RemoveAll(c => c["id"]!.GetValue<string>() == cid) > 0 ? new FakeResponse(204, []) : null,
            _ => null,
        };
    }

    private static int TextLength(JsonNode? node) => Text(node).Length;

    public static string Text(JsonNode? node) => node switch
    {
        JsonObject o => (o["type"]?.GetValue<string>() == "text" ? o["text"]?.GetValue<string>() ?? "" : "") + string.Concat(o.Select(p => Text(p.Value))),
        JsonArray a => string.Concat(a.Select(Text)),
        _ => "",
    };

    private FakeResponse? Replaced(Issue issue, string commentId, JsonNode? adf)
    {
        if (issue.Comments.FirstOrDefault(c => c["id"]!.GetValue<string>() == commentId) is not { } comment) return null;
        comment["body"] = adf?.DeepClone();
        comment["updated"] = Issue.Stamp(Tick());
        return Json(200, new JsonObject { ["id"] = commentId });
    }

    private FakeResponse Added(Issue issue, List<JsonObject> list, JsonObject entry)
    {
        entry["id"] = (nextId++).ToString(CultureInfo.InvariantCulture);
        entry["author"] = Person("acc-bot");
        entry["created"] = Issue.Stamp(Tick());
        list.Add(entry);
        issue.Updated = clock;
        return Json(201, new JsonObject { ["id"] = entry["id"]!.GetValue<string>() });
    }

    private FakeResponse? Route(string method, string path, string body)
    {
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return (method, parts) switch
        {
            ("GET", [_, _, _, "attachment", "content", var aid]) => AttachmentById(aid) is not null
                ? new FakeResponse(303, [], "text/plain", new Dictionary<string, string> { ["Location"] = $"{BaseUrl}/media/{aid}" })
                : Json(404, new JsonObject()),
            ("GET", ["media", var aid]) => AttachmentById(aid) is { } file ? Downloaded(file) : Json(404, new JsonObject()),
            ("GET", [_, _, _, "myself"]) => Json(200, new JsonObject { ["accountId"] = "acc-bot", ["displayName"] = "Copilot Bot" }),
            ("POST", [_, _, _, "search", "jql"]) => Search(body),
            ("POST", [_, _, _, "search", "approximate-count"]) => Json(200, new JsonObject
                { ["count"] = Matching(JsonNode.Parse(body)?["jql"]?.GetValue<string>() ?? "").Count() }),
            ("POST", [_, _, _, "issue"]) => Create(body),
            ("GET", [_, _, _, "issue", var id]) => Find(id) is { } i ? Json(200, i.ToJson()) : Json(404, new JsonObject
                { ["errorMessages"] = new JsonArray((JsonNode)"Issue does not exist or you do not have permission to see it.") }),
            ("PUT", [_, _, _, "issue", var id]) => Find(id) is { } i ? Update(i, body) : Json(404, new JsonObject()),
            ("GET", [_, _, _, "issue", var id, "transitions"]) => Find(id) is { } i ? Transitions(i) : Json(404, new JsonObject()),
            ("POST", [_, _, _, "issue", var id, "transitions"]) => Find(id) is { } i ? Transition(i, body) : Json(404, new JsonObject()),
            ("GET", [_, _, _, "issue", var id, "changelog"]) => Find(id) is { } i ? Json(200, Issue.Page(i.Changelog, "values", 0, 100)) : null,
            ("GET", [_, _, _, "status"]) => Statuses(),
            ("GET", [_, _, _, "project", "search"]) => Projects(),
            (_, [_, _, _, "issue", _, "comment" or "worklog"]) => null,
            (_, [_, _, _, "issue", _, "comment", _]) => null,
            _ => Json(404, new JsonObject()),
        };
    }

    private Attachment? AttachmentById(string id) => Issues.Values.SelectMany(i => i.Attachments).FirstOrDefault(a => a.Id == id);

    private FakeResponse Downloaded(Attachment file)
    {
        Downloads.Enqueue(file.Id);
        return new FakeResponse(200, file.Content, file.MediaType);
    }

    private FakeResponse Projects() => Json(200, new JsonObject
    {
        ["values"] = new JsonArray([.. Issues.Values.Select(i => i.Project).Distinct().Order(StringComparer.Ordinal)
            .Select(k => (JsonNode?)new JsonObject { ["key"] = k, ["name"] = "Project " + k })]),
        ["isLast"] = true,
    });

    private Issue? Find(string idOrKey) => Issues.TryGetValue(idOrKey, out var i) ? i : Issues.Values.FirstOrDefault(x => x.Key == idOrKey);

    private FakeResponse Search(string body)
    {
        if (Throttle > 0)
        {
            Throttle--;
            return new FakeResponse(429, [], "application/json", new Dictionary<string, string> { ["Retry-After"] = "1" });
        }
        var start = JsonNode.Parse(body)?["nextPageToken"]?.GetValue<string>() is { } t ? int.Parse(t, CultureInfo.InvariantCulture) : 0;
        var jql = JsonNode.Parse(body)?["jql"]?.GetValue<string>() ?? "";
        Queries.Enqueue(jql);
        var since = HonorUpdated ? Since(jql) : null;
        var ordered = Matching(jql).Where(i => since is not { } s || i.Updated >= s).OrderBy(i => i.Updated).ThenBy(i => i.Id, StringComparer.Ordinal).ToList();
        var page = new JsonArray([.. ordered.Skip(start).Take(PageSize).Select(i => (JsonNode?)i.ToJson())]);
        var last = start + PageSize >= ordered.Count;
        var reply = new JsonObject { ["issues"] = page, ["isLast"] = last };
        if (!last) reply["nextPageToken"] = (start + PageSize).ToString(CultureInfo.InvariantCulture);
        return Json(200, reply);
    }

    private IEnumerable<Issue> Matching(string jql)
    {
        var keys = Regex.Match(jql, @"key in \(([^)]*)\)");
        var project = Regex.Match(jql, "^\\(?project = \"([A-Z0-9_]+)\"\\)?$");
        if (keys.Success)
        {
            var wanted = keys.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries).ToHashSet(StringComparer.Ordinal);
            return Issues.Values.Where(i => wanted.Contains(i.Key));
        }
        return project.Success ? Issues.Values.Where(i => i.Project == project.Groups[1].Value) : Issues.Values;
    }

    private static DateTimeOffset? Since(string jql)
    {
        var match = Regex.Match(jql, "updated >= \"([0-9]{4}-[0-9]{2}-[0-9]{2} [0-9]{2}:[0-9]{2})\"");
        return match.Success
            ? DateTimeOffset.ParseExact(match.Groups[1].Value, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal)
            : null;
    }

    private FakeResponse Create(string body)
    {
        var fields = JsonNode.Parse(body)!["fields"]!.AsObject();
        var issue = Add(fields["project"]!["key"]!.GetValue<string>(), fields["summary"]!.GetValue<string>(), i => i.Apply(fields));
        if (AfterCreate is { } after)
        {
            AfterCreate = null;
            after(issue);
        }
        return Json(201, new JsonObject { ["id"] = issue.Id, ["key"] = issue.Key });
    }

    private FakeResponse Update(Issue issue, string body)
    {
        issue.Apply(JsonNode.Parse(body)!["fields"]!.AsObject());
        issue.Updated = Tick();
        if (AfterUpdate is { } after)
        {
            AfterUpdate = null;
            after(issue);
            issue.Updated = Tick();
        }
        return new FakeResponse(204, []);
    }

    private static FakeResponse Transitions(Issue issue)
    {
        var all = new[] { ("11", "To Do"), ("21", "In Progress"), ("31", "Done") };
        return Json(200, new JsonObject
        {
            ["transitions"] = new JsonArray([.. all.Where(s => s.Item2 != issue.Status).Select(s => (JsonNode?)new JsonObject
                { ["id"] = s.Item1, ["name"] = "Move to " + s.Item2, ["to"] = new JsonObject
                    { ["name"] = s.Item2, ["statusCategory"] = new JsonObject { ["key"] = new Issue { Status = s.Item2 }.Category } } })]),
        });
    }

    private FakeResponse Transition(Issue issue, string body)
    {
        var id = JsonNode.Parse(body)!["transition"]!["id"]!.GetValue<string>();
        if (RefuseTransition is { } reason)
            return Json(400, new JsonObject { ["errorMessages"] = new JsonArray(), ["errors"] = new JsonObject { ["resolution"] = reason } });
        issue.Updated = Tick();
        issue.Record(issue.Updated, id switch { "11" => "To Do", "21" => "In Progress", "31" => "Done", _ => issue.Status });
        return new FakeResponse(204, []);
    }

    private static FakeResponse Json(int status, JsonObject body) => new(status, Encoding.UTF8.GetBytes(body.ToJsonString()), "application/json");

    public sealed record Attachment(string Id, string Name, string MediaType, byte[] Content);

    public sealed class Issue
    {
        public string Id { get; set; } = "";
        public string Key { get; set; } = "";
        public string Project { get; set; } = "";
        public string Summary { get; set; } = "";
        public JsonNode? Description { get; set; }
        public string Status { get; set; } = "To Do";
        public string? Assignee { get; set; }
        public string? Priority { get; set; } = "Medium";
        public string? Due { get; set; }
        public List<string> Labels { get; set; } = [];
        public long? Estimate { get; set; }
        public decimal? Points { get; set; }
        public DateTimeOffset Created { get; set; }
        public DateTimeOffset Updated { get; set; }
        public List<JsonObject> Comments { get; } = [];
        public List<JsonObject> Worklogs { get; } = [];
        public List<JsonObject> Changelog { get; } = [];
        public List<Attachment> Attachments { get; } = [];
        public string? ParentId { get; set; }
        public string? BrokenCreated { get; set; }

        public string Category => Status switch { "Done" => "done", "In Progress" => "indeterminate", _ => "new" };

        public void Apply(JsonObject f)
        {
            if (f["summary"] is { } s) Summary = s.GetValue<string>();
            if (f.ContainsKey("description")) Description = f["description"]?.DeepClone();
            if (f.ContainsKey("assignee")) Assignee = f["assignee"]?["accountId"]?.GetValue<string>();
            if (f.ContainsKey("priority")) Priority = f["priority"]?["name"]?.GetValue<string>();
            if (f.ContainsKey("duedate")) Due = f["duedate"]?.GetValue<string>();
            if (f["labels"] is JsonArray labels) Labels = [.. labels.Select(l => l!.GetValue<string>())];
            if (f.ContainsKey(StoryPoints)) Points = f[StoryPoints]?.GetValue<decimal>();
            if (f["timetracking"]?["originalEstimate"]?.GetValue<string>() is { } e && e.EndsWith('m'))
                Estimate = long.Parse(e[..^1], CultureInfo.InvariantCulture) * 60;
        }

        public JsonObject ToJson() => new()
        {
            ["id"] = Id, ["key"] = Key,
            ["fields"] = new JsonObject
            {
                ["summary"] = Summary, ["description"] = Description?.DeepClone(),
                ["status"] = new JsonObject { ["name"] = Status, ["statusCategory"] = new JsonObject { ["key"] = Category } },
                ["assignee"] = Assignee is null ? null : new JsonObject { ["accountId"] = Assignee, ["displayName"] = "Person " + Assignee },
                ["reporter"] = new JsonObject { ["accountId"] = "acc-reporter", ["displayName"] = "Rita Reporter" },
                ["priority"] = Priority is null ? null : new JsonObject { ["name"] = Priority },
                ["duedate"] = Due, ["labels"] = new JsonArray([.. Labels.Select(l => (JsonNode?)l)]),
                ["timeoriginalestimate"] = Estimate, [StoryPoints] = Points,
                ["created"] = BrokenCreated ?? Stamp(Created), ["updated"] = Stamp(Updated),
                ["comment"] = Page(Comments, "comments", 0, 2), ["worklog"] = Page(Worklogs, "worklogs", 0, 2),
                ["project"] = new JsonObject { ["key"] = Project, ["name"] = "Project " + Project },
                ["attachment"] = new JsonArray([.. Attachments.Select(a => (JsonNode?)new JsonObject
                    { ["id"] = a.Id, ["filename"] = a.Name, ["mimeType"] = a.MediaType, ["size"] = a.Content.Length })]),
                ["parent"] = ParentId is null ? null : new JsonObject { ["id"] = ParentId },
            },
        };

        public void Record(DateTimeOffset at, string to)
        {
            Changelog.Add(new JsonObject
            {
                ["id"] = (Changelog.Count + 1).ToString(CultureInfo.InvariantCulture), ["created"] = Stamp(at),
                ["items"] = new JsonArray((JsonNode)new JsonObject { ["field"] = "status", ["fromString"] = Status, ["toString"] = to }),
            });
            Status = to;
        }

        public static JsonObject Page(List<JsonObject> list, string name, int start, int size) => new()
        {
            [name] = new JsonArray([.. list.Skip(start).Take(size).Select(e => (JsonNode?)e.DeepClone())]), ["startAt"] = start, ["maxResults"] = size,
            ["total"] = list.Count,
        };

        public static JsonObject AdfWithImage(string text, string imageName) => new()
        {
            ["type"] = "doc", ["version"] = 1,
            ["content"] = new JsonArray(
                JsonDocumentParagraph(text),
                new JsonObject
                {
                    ["type"] = "mediaSingle",
                    ["content"] = new JsonArray((JsonNode)new JsonObject
                    {
                        ["type"] = "media", ["attrs"] = new JsonObject
                            { ["id"] = Guid.CreateVersion7().ToString(), ["type"] = "file", ["collection"] = "", ["alt"] = imageName },
                    }),
                }),
        };

        public static string Stamp(DateTimeOffset at) => at.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff", CultureInfo.InvariantCulture) + "+0000";

        public static JsonObject Adf(params string[] paragraphs) => new()
        {
            ["type"] = "doc", ["version"] = 1,
            ["content"] = new JsonArray([.. paragraphs.Select(p => (JsonNode?)JsonDocumentParagraph(p))]),
        };

        private static JsonObject JsonDocumentParagraph(string text) =>
            text.StartsWith("**", StringComparison.Ordinal)
                ? new JsonObject { ["type"] = "paragraph", ["content"] = new JsonArray((JsonNode)new JsonObject
                    { ["type"] = "text", ["text"] = text.Trim('*'), ["marks"] = new JsonArray((JsonNode)new JsonObject { ["type"] = "strong" }) }) }
                : new JsonObject { ["type"] = "paragraph", ["content"] = new JsonArray((JsonNode)new JsonObject { ["type"] = "text", ["text"] = text }) };
    }
}
