using System.Text;
using System.Text.Json.Nodes;
using Copilot.Contracts.V1;
using Grpc.Core;
using Grpc.Net.Client;

namespace Copilot.Scenarios;

public static partial class GrpcScenarios
{
    private static readonly TimeSpan ContextPurgeWait = TimeSpan.FromMinutes(2);

    private static async Task<string?> KnowledgeContextFolder(GrpcChannel channel, IdentityService.IdentityServiceClient identity, Metadata auth, string folder, string url, string apiKey)
    {
        var ws = (await identity.GetMeAsync(new GetMeRequest(), auth)).Workspaces[0].WorkspaceId;
        var contexts = new ContextService.ContextServiceClient(channel);
        var knowledge = new KnowledgeService.KnowledgeServiceClient(channel);
        var documents = KnowledgeDocuments(folder);
        if (documents.Count == 0) return $"no .md files under {folder}";
        var name = "scenario-ctx-" + Guid.CreateVersion7().ToString("N")[^8..];
        var pack = (await contexts.SaveContextPackAsync(new SaveContextPackRequest { Layer = "workspace", WorkspaceId = ws, Name = name, Title = name }, auth)).Pack.Id;
        string? connector = null;
        try
        {
            connector = (await knowledge.SaveConnectorAsync(new SaveConnectorRequest
            {
                WorkspaceId = ws, Name = name, Kind = "push", Scope = "workspace", Timezone = "UTC", Enabled = true, Target = "context", ContextPackId = pack,
            }, auth)).Connector.Id;
            var first = await PushAllAsync(knowledge, auth, ws, connector, documents);
            var second = await PushAllAsync(knowledge, auth, ws, connector, documents);
            if (first.Count(r => r == "added") != documents.Count) return "first push: " + Tally(first);
            if (second.Any(r => r != "unchanged")) return "second push: " + Tally(second);
            return await WaitContextReadyAsync(contexts, auth, pack, documents.Count)
                ?? await ContextOverMcpAsync(url, apiKey, ws, name, documents);
        }
        finally
        {
            await ContextFolderCleanupAsync(contexts, knowledge, auth, ws, pack, connector);
        }
    }

    private static string Tally(List<string> results) => string.Join(",", results.GroupBy(r => r).Select(g => g.Key + "=" + g.Count()));

    private static async Task<string?> WaitContextReadyAsync(ContextService.ContextServiceClient contexts, Metadata auth, string pack, int expected)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var states = "";
        while (clock.Elapsed < ReadyWait)
        {
            var items = await ContextItemsAsync(contexts, auth, pack);
            states = string.Join(",", items.GroupBy(i => i.EmbedStatus).Select(g => g.Key + "=" + g.Count()));
            if (items.Count == expected && items.All(i => i.EmbedStatus is "ready" or "failed"))
                return items.All(i => i.EmbedStatus == "ready") ? null : "failed items: " + string.Join("; ", items.Where(i => i.EmbedStatus == "failed").Take(3).Select(i => i.Path + " " + i.EmbedError));
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
        return $"context items not ready after {ReadyWait.TotalSeconds} s: {states}";
    }

    private static async Task<List<ContextItem>> ContextItemsAsync(ContextService.ContextServiceClient contexts, Metadata auth, string pack)
    {
        List<ContextItem> all = [];
        var request = new ListContextItemsRequest { PackId = pack, Limit = 200 };
        while (true)
        {
            var page = await contexts.ListContextItemsAsync(request, auth);
            all.AddRange(page.Items);
            if (page.Next.Length == 0 || page.Items.Count == 0) return all;
            request.After = page.Next;
        }
    }

    private static async Task<string?> ContextOverMcpAsync(string url, string apiKey, string ws, string pack, List<(string Id, string Name, byte[] Content, string Query)> documents)
    {
        using var http = new HttpClient { BaseAddress = new Uri(url), Timeout = TimeSpan.FromMinutes(2) };
        var (init, session) = await McpPostAsync(http, apiKey, ws, null, new JsonObject { ["protocolVersion"] = "2025-06-18", ["clientInfo"] = new JsonObject { ["name"] = "scenarios" } }, "initialize");
        if (session is null || init["result"]?["capabilities"]?["resources"] is null) return "initialize: " + init.ToJsonString();
        var prefix = $"context://workspace/{pack}/";
        var listed = await McpToolAsync(http, apiKey, ws, session, "context_list", new JsonObject { ["layer"] = "workspace", ["limit"] = 200 });
        var uris = listed?["items"]?.AsArray().Select(i => i!["uri"]!.GetValue<string>()).Where(u => u.StartsWith(prefix, StringComparison.Ordinal)).ToList() ?? [];
        if (uris.Count != documents.Count) return $"context_list: {uris.Count} of {documents.Count} items (more={listed?["more"]})";
        var skill = documents.FirstOrDefault(d => d.Id.EndsWith("/SKILL.md", StringComparison.Ordinal) && FrontMatterDescription(d.Content).Length >= 20);
        if (skill.Id is null) return "no SKILL.md with a front matter description";
        var got = await McpToolAsync(http, apiKey, ws, session, "context_get", new JsonObject { ["uri"] = prefix + skill.Id, ["length"] = 100000 });
        if (got?["content"]?.GetValue<string>() != Encoding.UTF8.GetString(skill.Content)) return $"context_get {skill.Id}: content differs from the file";
        var description = FrontMatterDescription(skill.Content);
        var found = await McpToolAsync(http, apiKey, ws, session, "context_search", new JsonObject { ["query"] = description, ["limit"] = 5 });
        var hits = found?["results"]?.AsArray().Select(r => r!["uri"]!.GetValue<string>()).ToList() ?? [];
        if (!hits.Contains(prefix + skill.Id)) return $"context_search '{description}': {string.Join(", ", hits)}";
        return await ContextResourcesOverMcpAsync(http, apiKey, ws, pack, documents);
    }

    private static async Task<string?> ContextResourcesOverMcpAsync(HttpClient http, string apiKey, string ws, string pack, List<(string Id, string Name, byte[] Content, string Query)> documents)
    {
        var prefix = $"context://workspace/{pack}/";
        string? cursor = null;
        var seen = 0;
        for (var page = 0; page < 100; page++)
        {
            var (list, _) = await McpPostAsync(http, apiKey, ws, null, cursor is null ? new JsonObject() : new JsonObject { ["cursor"] = cursor }, "resources/list");
            seen += list["result"]?["resources"]?.AsArray().Count(r => r!["uri"]!.GetValue<string>().StartsWith(prefix, StringComparison.Ordinal)) ?? 0;
            cursor = list["result"]?["nextCursor"]?.GetValue<string>();
            if (cursor is null) break;
        }
        if (seen != documents.Count) return $"resources/list: {seen} of {documents.Count} pack resources";
        var (prompts, _) = await McpPostAsync(http, apiKey, ws, null, new JsonObject(), "prompts/list");
        var mine = prompts["result"]?["prompts"]?.AsArray().Count(p => p!["name"]!.GetValue<string>().StartsWith($"workspace.{pack}.", StringComparison.Ordinal)) ?? -1;
        var skills = documents.Count(d => d.Id.Split('/') is { Length: >= 3 } parts && parts[^1] == "SKILL.md" && parts[^3] == "skills");
        return mine == skills ? null : $"prompts/list: {mine} prompts for {skills} skills";
    }

    private static async Task<JsonObject?> McpToolAsync(HttpClient http, string apiKey, string ws, string session, string tool, JsonObject arguments)
    {
        var (reply, _) = await McpPostAsync(http, apiKey, ws, session, new JsonObject { ["name"] = tool, ["arguments"] = arguments }, "tools/call");
        if (reply["result"]?["isError"]?.GetValue<bool>() != false) return null;
        return JsonNode.Parse(reply["result"]!["content"]![0]!["text"]!.GetValue<string>()) as JsonObject;
    }

    private static async Task<(JsonObject Body, string? Session)> McpPostAsync(HttpClient http, string apiKey, string ws, string? session, JsonObject parameters, string method)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/mcp")
        {
            Content = new StringContent(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = method, ["params"] = parameters }.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
        request.Headers.Add("X-Copilot-Workspace", ws);
        request.Headers.Accept.ParseAdd("application/json, text/event-stream");
        if (session is not null) request.Headers.Add("Mcp-Session-Id", session);
        using var response = await http.SendAsync(request);
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync()) as JsonObject ?? throw new InvalidOperationException($"{method}: HTTP {(int)response.StatusCode}");
        return (body, response.Headers.TryGetValues("Mcp-Session-Id", out var values) ? values.FirstOrDefault() : session);
    }

    private static string FrontMatterDescription(byte[] content)
    {
        var lines = Encoding.UTF8.GetString(content).Replace("\r", "").Split('\n');
        if (lines.Length < 3 || lines[0].Trim() != "---") return "";
        foreach (var line in lines.Skip(1).TakeWhile(l => l.Trim() != "---"))
        {
            if (!line.StartsWith("description:", StringComparison.Ordinal)) continue;
            var value = line["description:".Length..].Trim();
            return value is ">" or "|" or ">-" or "|-" or "" ? "" : value.Trim('"', '\'');
        }
        return "";
    }

    private static async Task ContextFolderCleanupAsync(ContextService.ContextServiceClient contexts, KnowledgeService.KnowledgeServiceClient knowledge, Metadata auth, string ws, string pack, string? connector)
    {
        if (connector is not null)
        {
            await knowledge.DeleteConnectorAsync(new DeleteConnectorRequest { WorkspaceId = ws, Id = connector, KeepSources = false }, auth);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (clock.Elapsed < ContextPurgeWait && (await ContextItemsAsync(contexts, auth, pack)).Count > 0) await Task.Delay(TimeSpan.FromSeconds(3));
        }
        await contexts.DeleteContextPackAsync(new DeleteContextPackRequest { Id = pack }, auth);
    }
}
