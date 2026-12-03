using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Copilot.Scenarios;

public sealed class FakeJira : IAsyncDisposable
{
    public const string StoryPoints = "customfield_10016";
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
    public ConcurrentQueue<string> Requests => server.Requests;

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
            var number = Issues.Values.Count(i => i.Project == project) + 1;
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

    public ValueTask DisposeAsync() => server.DisposeAsync();

    private DateTimeOffset Tick() => clock = clock.AddMinutes(1);

    private FakeResponse Handle(HttpListenerRequest request)
    {
        var expected = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(Email + ":" + Token));
        if (request.Headers["Authorization"] != expected) return Json(401, new JsonObject { ["errorMessages"] = new JsonArray((JsonNode)"Unauthorized") });
        var path = request.Url!.AbsolutePath;
        var body = new StreamReader(request.InputStream, Encoding.UTF8).ReadToEnd();
        if (request.HttpMethod != "GET") Writes.Enqueue($"{request.HttpMethod} {path} {body}");
        lock (gate) return Route(request.HttpMethod, path, body);
    }

    private FakeResponse Route(string method, string path, string body)
    {
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return (method, parts) switch
        {
            ("GET", [_, _, _, "myself"]) => Json(200, new JsonObject { ["accountId"] = "acc-bot", ["displayName"] = "Copilot Bot" }),
            ("POST", [_, _, _, "search", "jql"]) => Search(body),
            ("POST", [_, _, _, "issue"]) => Create(body),
            ("GET", [_, _, _, "issue", var id]) => Find(id) is { } i ? Json(200, i.ToJson()) : Json(404, new JsonObject()),
            ("PUT", [_, _, _, "issue", var id]) => Find(id) is { } i ? Update(i, body) : Json(404, new JsonObject()),
            ("GET", [_, _, _, "issue", var id, "transitions"]) => Find(id) is { } i ? Transitions(i) : Json(404, new JsonObject()),
            ("POST", [_, _, _, "issue", var id, "transitions"]) => Find(id) is { } i ? Transition(i, body) : Json(404, new JsonObject()),
            ("GET", [_, _, _, "issue", _, "changelog"]) => Json(200, new JsonObject { ["values"] = new JsonArray() }),
            _ => Json(404, new JsonObject()),
        };
    }

    private Issue? Find(string idOrKey) => Issues.TryGetValue(idOrKey, out var i) ? i : Issues.Values.FirstOrDefault(x => x.Key == idOrKey);

    private FakeResponse Search(string body)
    {
        if (Throttle > 0)
        {
            Throttle--;
            return new FakeResponse(429, [], "application/json", new Dictionary<string, string> { ["Retry-After"] = "1" });
        }
        var start = JsonNode.Parse(body)?["nextPageToken"]?.GetValue<string>() is { } t ? int.Parse(t, CultureInfo.InvariantCulture) : 0;
        var ordered = Issues.Values.OrderBy(i => i.Updated).ThenBy(i => i.Id, StringComparer.Ordinal).ToList();
        var page = new JsonArray([.. ordered.Skip(start).Take(PageSize).Select(i => (JsonNode?)i.ToJson())]);
        var last = start + PageSize >= ordered.Count;
        var reply = new JsonObject { ["issues"] = page, ["isLast"] = last };
        if (!last) reply["nextPageToken"] = (start + PageSize).ToString(CultureInfo.InvariantCulture);
        return Json(200, reply);
    }

    private FakeResponse Create(string body)
    {
        var fields = JsonNode.Parse(body)!["fields"]!.AsObject();
        var issue = Add(fields["project"]!["key"]!.GetValue<string>(), fields["summary"]!.GetValue<string>(), i => i.Apply(fields));
        return Json(201, new JsonObject { ["id"] = issue.Id, ["key"] = issue.Key });
    }

    private FakeResponse Update(Issue issue, string body)
    {
        issue.Apply(JsonNode.Parse(body)!["fields"]!.AsObject());
        issue.Updated = Tick();
        return new FakeResponse(204, []);
    }

    private static FakeResponse Transitions(Issue issue)
    {
        var all = new[] { ("11", "To Do"), ("21", "In Progress"), ("31", "Done") };
        return Json(200, new JsonObject
        {
            ["transitions"] = new JsonArray([.. all.Where(s => s.Item2 != issue.Status).Select(s => (JsonNode?)new JsonObject
                { ["id"] = s.Item1, ["name"] = "Move to " + s.Item2, ["to"] = new JsonObject { ["name"] = s.Item2 } })]),
        });
    }

    private FakeResponse Transition(Issue issue, string body)
    {
        var id = JsonNode.Parse(body)!["transition"]!["id"]!.GetValue<string>();
        issue.Status = id switch { "11" => "To Do", "21" => "In Progress", "31" => "Done", _ => issue.Status };
        issue.Updated = Tick();
        return new FakeResponse(204, []);
    }

    private static FakeResponse Json(int status, JsonObject body) => new(status, Encoding.UTF8.GetBytes(body.ToJsonString()), "application/json");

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
                ["created"] = Stamp(Created), ["updated"] = Stamp(Updated),
                ["project"] = new JsonObject { ["key"] = Project, ["name"] = "Project " + Project },
            },
        };

        private static string Stamp(DateTimeOffset at) => at.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff", CultureInfo.InvariantCulture) + "+0000";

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
