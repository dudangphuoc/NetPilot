using System.Text;
using System.Text.Json.Nodes;
using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Context;
using Copilot.Modules.Knowledge.Context.Commands;
using Copilot.Modules.Knowledge.Persistence;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Scenarios;

public static partial class KnowledgeScenarios
{
    private static IEnumerable<Scenario> ContextScenarios(RunsFixture f)
    {
        yield return new("knowledge_context_pack_permissions", () => CtPermissions(f));
        yield return new("knowledge_context_summary_from_frontmatter", () => CtSummary(f));
        yield return new("knowledge_context_versions_keep_k", () => CtVersions(f));
        yield return new("knowledge_context_embed_and_search", () => CtEmbedSearch(f));
        yield return new("knowledge_context_reader_uri_and_prompts", () => CtReader(f));
        yield return new("knowledge_context_tools", () => CtTools(f));
        yield return new("knowledge_context_stale_and_touch", () => CtStale(f));
        yield return new("knowledge_context_limits", () => CtLimits(f));
        yield return new("knowledge_context_settings_admin_only", () => CtSettings(f));
        yield return new("knowledge_context_writer_sync", () => CtWriterSync(f));
    }

    private static Task<ContextPackView> CtPackAsync(RunsFixture f, Guid user, string layer, Guid? ws, string name, bool admin = false) =>
        f.As(user, m => m.Send(new SaveContextPackCommand(null, layer, ws, name + "-" + Guid.CreateVersion7().ToString("N")[^8..], "", "", false, "")).AsTask(), admin);

    private static Task<ContextItemView> CtItemAsync(RunsFixture f, Guid user, Guid pack, string path, string content, Guid? id = null, string title = "",
        bool admin = false) =>
        f.As(user, m => m.Send(new SaveContextItemCommand(id, pack, path, "", title, "", content)).AsTask(), admin);

    private static async Task CtEmbedAllAsync(RunsFixture f)
    {
        while (await f.Get<ContextEmbedder>().EmbedNextAsync(CancellationToken.None)) { }
    }

    private static async Task<T> CtWithSettingsAsync<T>(RunsFixture f, Func<ContextSettingsValues, ContextSettingsValues> change, Func<Task<T>> body)
    {
        var before = await f.As(f.Gina, m => m.Query(new GetContextSettingsQuery()).AsTask());
        await f.As(f.Gina, m => m.Send(new SetContextSettingsCommand(change(before))).AsTask(), true);
        try { return await body(); }
        finally { await f.As(f.Gina, m => m.Send(new SetContextSettingsCommand(before)).AsTask(), true); }
    }

    private static async Task<T> CtKeyAsync<T>(RunsFixture f, Guid user, bool admin, Guid? keyWorkspace, Func<IMediator, Task<T>> body)
    {
        await using var sc = f.Get<IServiceScopeFactory>().CreateAsyncScope();
        sc.ServiceProvider.GetRequiredService<CurrentUser>().SignIn(user, admin, keyWorkspace);
        return await body(sc.ServiceProvider.GetRequiredService<IMediator>());
    }

    private static Task CtDropAsync(RunsFixture f, Guid pack) => f.As(f.Gina, m => m.Send(new DeleteContextPackCommand(pack)).AsTask(), true);

    private static async Task<string?> CtPermissions(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "ctx-perm");
        var memberWorkspace = await Throws<ForbiddenException>(() => CtPackAsync(f, f.Frank, ContextLayers.Workspace, ws, "team"));
        var memberShared = await Throws<ForbiddenException>(() => CtPackAsync(f, f.Frank, ContextLayers.Shared, null, "everyone"));
        var keyShared = await Throws<ForbiddenException>(() => CtKeyAsync(f, f.Gina, true, ws, m => m.Send(new SaveContextPackCommand(null, ContextLayers.Shared,
            null, "key-shared", "", "", false, "")).AsTask()));
        var shared = await CtPackAsync(f, f.Gina, ContextLayers.Shared, null, "admin-shared", admin: true);
        var mine = await CtPackAsync(f, f.Gina, ContextLayers.Personal, ws, "gina-notes");
        var item = await CtItemAsync(f, f.Gina, mine.Pack.Id, "notes.md", "Gina private notes.");
        var frankList = await f.As(f.Frank, m => m.Query(new ListContextPacksQuery(ws)).AsTask());
        var adminList = await f.As(f.Erin, m => m.Query(new ListContextPacksQuery(ws)).AsTask(), true);
        var frankGet = await Throws<NotFoundException>(() => f.As(f.Frank, m => m.Query(new GetContextItemQuery(item.Item.Id, 0)).AsTask()));
        var adminGet = await Throws<NotFoundException>(() => f.As(f.Erin, m => m.Query(new GetContextItemQuery(item.Item.Id, 0)).AsTask(), true));
        var frankEditShared = await Throws<ForbiddenException>(() => CtItemAsync(f, f.Frank, shared.Pack.Id, "x.md", "x"));
        var frankMove = await Throws<NotFoundException>(() => f.As(f.Frank, m => m.Send(new SaveContextItemCommand(item.Item.Id, shared.Pack.Id, "notes.md", "", "", "",
            "x")).AsTask()));
        await CtDropAsync(f, shared.Pack.Id);
        return Expect(memberWorkspace?.Reason == "IAM_PERMISSION_DENIED", $"member created a workspace pack: {memberWorkspace?.Reason}")
            ?? Expect(memberShared?.Reason == "IAM_PERMISSION_DENIED", $"member created a shared pack: {memberShared?.Reason}")
            ?? Expect(keyShared?.Reason == "IAM_PERMISSION_DENIED", $"admin with a workspace key created a shared pack: {keyShared?.Reason}")
            ?? Expect(shared.Pack is { Layer: "shared", WorkspaceId: null, OwnerUserId: null }, "admin shared pack")
            ?? Expect(frankList.All(p => p.Pack.Id != mine.Pack.Id) && frankList.Any(p => p.Pack.Id == shared.Pack.Id && !p.Editable), "member list")
            ?? Expect(adminList.All(p => p.Pack.Id != mine.Pack.Id), "instance admin sees another user's personal pack")
            ?? Expect(frankGet?.Reason == "KNOWLEDGE_CONTEXT_NOT_FOUND" && adminGet?.Reason == "KNOWLEDGE_CONTEXT_NOT_FOUND", "personal item read by others")
            ?? Expect(frankEditShared?.Reason == "IAM_PERMISSION_DENIED", $"member edited a shared pack: {frankEditShared?.Reason}")
            ?? Expect(frankMove?.Reason == "KNOWLEDGE_CONTEXT_NOT_FOUND", "another user's item id with a different pack did not answer not found");
    }

    private const string SkillDoc = "---\nname: plan-authoring\ndescription: \"Write plans from measured facts, then hand waves to agents.\"\n---\n# Plans\n\nBody text.\n";

    private static async Task<string?> CtSummary(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "ctx-summary");
        var pack = (await CtPackAsync(f, f.Gina, ContextLayers.Workspace, ws, "summary")).Pack.Id;
        var tokens = (await f.Get<ContextSettingsCache>().GetAsync(CancellationToken.None)).SummaryTokens;
        var paragraph = string.Join(' ', Enumerable.Range(0, 400).Select(i => "word" + i));
        var skill = await CtItemAsync(f, f.Gina, pack, "a/skills/x/SKILL.md", SkillDoc);
        var agent = await CtItemAsync(f, f.Gina, pack, "a/agents/y.md", "# Dev agent\n\n" + paragraph + "\n\nSecond paragraph.");
        var hook = await CtItemAsync(f, f.Gina, pack, "hooks/z/README.md", "Runs before every commit.");
        var rule = await CtItemAsync(f, f.Gina, pack, "CLAUDE.md", "# House rules\n\nNo comments in code.");
        var doc = await CtItemAsync(f, f.Gina, pack, "README.md", "Overview of the repo.");
        var folder = await CtItemAsync(f, f.Gina, pack, "b/skills/deploy/SKILL.md", "Deploy steps only.");
        await CtEmbedAllAsync(f);
        var same = await CtItemAsync(f, f.Gina, pack, skill.Item.Path, SkillDoc, skill.Item.Id, skill.Item.Title);
        var changed = await CtItemAsync(f, f.Gina, pack, skill.Item.Path, SkillDoc + "\nMore.", skill.Item.Id);
        return Expect(skill.Item is { Summary: "Write plans from measured facts, then hand waves to agents.", Title: "plan-authoring", Kind: "skill", Version: 1 },
                $"skill: {skill.Item.Title} | {skill.Item.Kind} | {skill.Item.Summary}")
            ?? Expect(agent.Item.Summary.StartsWith("word0 word1", StringComparison.Ordinal) && agent.Item.Summary.Length <= tokens * 3 + 1
                && agent.Item.Summary.EndsWith('…') && agent.Item is { Title: "Dev agent", Kind: "agent" }, $"agent: {agent.Item.Title} {agent.Item.Kind} {agent.Item.Summary.Length}")
            ?? Expect(hook.Item is { Kind: "hook", Title: "README", Summary: "Runs before every commit." }, $"hook: {hook.Item.Kind} {hook.Item.Title}")
            ?? Expect(rule.Item is { Kind: "rule", Title: "House rules", Summary: "No comments in code." }, $"rule: {rule.Item.Kind} {rule.Item.Title} {rule.Item.Summary}")
            ?? Expect(doc.Item.Kind == "doc" && folder.Item is { Title: "deploy", Kind: "skill" }, $"doc {doc.Item.Kind}, folder title {folder.Item.Title}")
            ?? Expect(same.Item.Version == 1 && same.Item.EmbedStatus == "ready", $"identical save: version {same.Item.Version}, {same.Item.EmbedStatus}")
            ?? Expect(changed.Item.Version == 2 && changed.Item.EmbedStatus == "queued", $"changed save: version {changed.Item.Version}, {changed.Item.EmbedStatus}");
    }

    private static Task<string?> CtVersions(RunsFixture f) => CtWithSettingsAsync(f, s => s with { KeepVersions = 3 }, async () =>
    {
        var ws = await WorkspaceAsync(f, "ctx-versions");
        var pack = (await CtPackAsync(f, f.Gina, ContextLayers.Workspace, ws, "versions")).Pack.Id;
        var item = await CtItemAsync(f, f.Gina, pack, "notes.md", "content v1");
        for (var v = 2; v <= 5; v++) item = await CtItemAsync(f, f.Gina, pack, "notes.md", "content v" + v, item.Item.Id);
        var versions = await f.As(f.Gina, m => m.Query(new ListContextItemVersionsQuery(item.Item.Id)).AsTask());
        var trimmed = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Query(new GetContextItemQuery(item.Item.Id, 1)).AsTask()));
        var fourth = await f.As(f.Gina, m => m.Query(new GetContextItemQuery(item.Item.Id, 4)).AsTask());
        return Expect(versions.Select(v => v.Version).SequenceEqual([5, 4, 3]), "versions " + string.Join(',', versions.Select(v => v.Version)))
            ?? Expect(trimmed?.Reason == "KNOWLEDGE_CONTEXT_NOT_FOUND", "version 1 still readable")
            ?? Expect(fourth.Item is { Version: 4, Content: "content v4" }, $"version 4: {fourth.Item.Version} {fourth.Item.Content}");
    });

    private static async Task<string?> CtEmbedSearch(RunsFixture f)
    {
        var (ws1, ws2) = (await WorkspaceAsync(f, "ctx-search-1"), await WorkspaceAsync(f, "ctx-search-2"));
        var pack = (await CtPackAsync(f, f.Gina, ContextLayers.Workspace, ws1, "search")).Pack.Id;
        await CtItemAsync(f, f.Gina, pack, "fruit.md", "Apples oranges and pears at the fruit market.");
        var b = await CtItemAsync(f, f.Gina, pack, "deploy.md", "Kubernetes deployment rollout with a canary zebra stage.");
        var c = await CtItemAsync(f, f.Gina, pack, "db.md", CtLongText());
        var personal = (await CtPackAsync(f, f.Gina, ContextLayers.Personal, ws1, "mine")).Pack.Id;
        var secret = await CtItemAsync(f, f.Gina, personal, "secret.md", "Gina notebook about the quokka colony.");
        var shared = (await CtPackAsync(f, f.Gina, ContextLayers.Shared, null, "glossary", admin: true)).Pack.Id;
        var glossary = await CtItemAsync(f, f.Gina, shared, "glossary.md", "Shared glossary entry for the platypus term.", admin: true);
        await CtEmbedAllAsync(f);
        var reader = f.Get<IContextReader>();
        Task<IReadOnlyList<ContextHit>> Search(Guid? ws, Guid user, string q) => reader.SearchAsync(new ContextScope(ws, user), q, 6, CancellationToken.None);
        var top = await Search(ws1, f.Gina, "kubernetes canary zebra rollout");
        var other = await Search(ws1, f.Frank, "quokka colony notebook");
        var elsewhere = await Search(ws2, f.Gina, "kubernetes canary zebra rollout");
        var sharedHits = await Search(ws2, f.Frank, "platypus glossary");
        var noWorkspace = await Search(null, f.Frank, "platypus glossary");
        var reuse = await CtChunkReuseAsync(f, pack, c);
        await CtDropAsync(f, shared);
        return Expect(top.Count > 0 && top[0].Entry.Id == b.Item.Id, "top hit " + string.Join(',', top.Select(h => h.Entry.Path)))
            ?? Expect(other.All(h => h.Entry.Id != secret.Item.Id), "personal item found by another member")
            ?? Expect(elsewhere.All(h => h.Entry.Id != b.Item.Id), "workspace item found from another workspace")
            ?? Expect(sharedHits.Any(h => h.Entry.Id == glossary.Item.Id) && noWorkspace.Any(h => h.Entry.Id == glossary.Item.Id), "shared item not found everywhere")
            ?? reuse;
    }

    private static string CtLongText() =>
        string.Join("\n\n", Enumerable.Range(0, 3).Select(p => string.Join(' ', Enumerable.Range(0, 170).Select(i => $"vacuum{p}x{i}"))));

    private static async Task<string?> CtChunkReuseAsync(RunsFixture f, Guid pack, ContextItemView item)
    {
        var marker = "[" + string.Join(',', Enumerable.Range(0, 1024).Select(i => i == 7 ? "1" : "0")) + "]";
        var last = await ScalarAsync(f.Connection, "SELECT max(ordinal) FROM knowledge.context_chunks WHERE item_id = @id", ("id", item.Item.Id));
        await ExecAsync(f.Connection, "UPDATE knowledge.context_chunks SET embedding = @v::halfvec WHERE item_id = @id AND ordinal = @o",
            ("v", marker), ("id", item.Item.Id), ("o", (int)last));
        var renamed = await CtItemAsync(f, f.Gina, pack, item.Item.Path, item.Item.Content.Length > 0 ? item.Item.Content : CtLongText(), item.Item.Id, "Vacuum notes");
        await CtEmbedAllAsync(f);
        var kept = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.context_chunks WHERE item_id = @id AND ordinal = @o AND embedding = @v::halfvec",
            ("id", item.Item.Id), ("o", (int)last), ("v", marker));
        var first = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.context_chunks WHERE item_id = @id AND ordinal = 0 AND embedding = @v::halfvec",
            ("id", item.Item.Id), ("v", marker));
        return Expect(last >= 1 && renamed.Item.Version == 2 && kept == 1 && first == 0, $"chunk reuse: chunks {last + 1}, version {renamed.Item.Version}, kept {kept}");
    }

    private static async Task<string?> CtReader(RunsFixture f)
    {
        var (ws, other) = (await WorkspaceAsync(f, "ctx-reader"), await WorkspaceAsync(f, "ctx-reader-2"));
        var pack = (await CtPackAsync(f, f.Gina, ContextLayers.Workspace, ws, "reader")).Pack;
        foreach (var (path, body) in new[] { ("b/doc.md", "Doc body."), ("a/skills/one/SKILL.md", "---\nname: Review Code\n---\nReview steps."),
                     ("c/skills/two/SKILL.md", "---\nname: review code\n---\nOther review."), ("a/x.md", "X body.") })
            await CtItemAsync(f, f.Gina, pack.Id, path, body);
        var reader = f.Get<IContextReader>();
        var scope = new ContextScope(ws, f.Gina);
        var all = await reader.ListAsync(scope, ContextLayers.Workspace, null, null, 100, CancellationToken.None);
        var page = await reader.ListAsync(scope, ContextLayers.Workspace, null, all[0].Uri, 1, CancellationToken.None);
        var prefix = $"context://workspace/{pack.Name}/";
        var doc = await reader.GetAsync(scope, prefix + "b/doc.md", CancellationToken.None);
        var foreign = await reader.GetAsync(new ContextScope(other, f.Gina), prefix + "b/doc.md", CancellationToken.None);
        var prompts = (await reader.PromptsAsync(scope, CancellationToken.None)).Where(p => p.Name.StartsWith($"workspace.{pack.Name}.", StringComparison.Ordinal)).ToList();
        var sorted = all.Select(e => e.Uri).Order(StringComparer.Ordinal).ToList();
        return Expect(all.Count == 4 && all.All(e => e.Uri.StartsWith(prefix, StringComparison.Ordinal)) && all.Select(e => e.Uri).SequenceEqual(sorted),
                "list " + string.Join(' ', all.Select(e => e.Uri)))
            ?? Expect(page.Count == 1 && page[0].Uri == all[1].Uri, "page after the first URI")
            ?? Expect(doc?.Content == "Doc body." && foreign is null, $"get: {doc?.Content}, other workspace {(foreign is null ? "null" : "visible")}")
            ?? Expect(prompts.Select(p => p.Name).SequenceEqual([$"workspace.{pack.Name}.review-code", $"workspace.{pack.Name}.review-code-2"]),
                "prompts " + string.Join(' ', prompts.Select(p => p.Name)));
    }

    private static async Task<string?> CtTools(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "ctx-tools");
        var pack = (await CtPackAsync(f, f.Gina, ContextLayers.Workspace, ws, "tools")).Pack;
        var item = await CtItemAsync(f, f.Gina, pack.Id, "release.md", "Release checklist: tag the commit, build the images, publish the chart.");
        await CtEmbedAllAsync(f);
        var tools = f.Get<IEnumerable<AITool>>().OfType<AIFunction>().ToDictionary(t => t.Name);
        var scope = new ProviderScope(ws, f.Gina);
        async Task<JsonNode> Call(string name, Dictionary<string, object?> args, ProviderScope s) =>
            JsonNode.Parse((await ToolInvoker.InvokeAsync(tools[name], args, s, 30, CancellationToken.None)).Json)!;
        var list = await Call("context_list", new() { ["layer"] = "workspace" }, scope);
        var get = await Call("context_get", new() { ["uri"] = item.Uri, ["length"] = 10 }, scope);
        var search = await Call("context_search", new() { ["query"] = "release checklist publish chart" }, scope);
        var anonymous = await Call("context_list", [], new ProviderScope(ws, null));
        return Expect(list["items"]!.AsArray().Any(i => i!["uri"]!.GetValue<string>() == item.Uri) && list["more"]!.GetValue<bool>() == false, "context_list " + list.ToJsonString())
            ?? Expect(get["truncated"]!.GetValue<bool>() && get["content"]!.GetValue<string>() == "Release ch" && get["kind"]!.GetValue<string>() == "doc",
                "context_get " + get.ToJsonString())
            ?? Expect(search["results"]!.AsArray().FirstOrDefault()?["uri"]?.GetValue<string>() == item.Uri, "context_search " + search.ToJsonString())
            ?? Expect(anonymous["error"]?.GetValue<string>() == "context needs a signed-in user", "anonymous " + anonymous.ToJsonString());
    }

    private static Task<string?> CtStale(RunsFixture f) => CtWithSettingsAsync(f, s => s with { StaleDays = 1 }, async () =>
    {
        var ws = await WorkspaceAsync(f, "ctx-stale");
        var pack = (await CtPackAsync(f, f.Gina, ContextLayers.Workspace, ws, "stale")).Pack;
        var item = await CtItemAsync(f, f.Gina, pack.Id, "old.md", "An old convention.");
        await ExecAsync(f.Connection, "UPDATE knowledge.context_items SET last_used_at = now() - interval '2 days' WHERE id = @id", ("id", item.Item.Id));
        var marked = await f.Get<ContextEmbedder>().MarkStaleAsync(CancellationToken.None);
        var stale = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.context_items WHERE id = @id AND stale", ("id", item.Item.Id));
        var tool = f.Get<IEnumerable<AITool>>().OfType<AIFunction>().First(t => t.Name == "context_get");
        await ToolInvoker.InvokeAsync(tool, new Dictionary<string, object?> { ["uri"] = item.Uri }, new ProviderScope(ws, f.Gina), 30, CancellationToken.None);
        var fresh = await ScalarAsync(f.Connection,
            "SELECT count(*) FROM knowledge.context_items WHERE id = @id AND NOT stale AND last_used_at > now() - interval '1 minute'", ("id", item.Item.Id));
        return Expect(marked >= 1 && stale == 1, $"marked {marked}, stale {stale}") ?? Expect(fresh == 1, "context_get did not clear stale");
    });

    private static async Task<string?> CtLimits(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "ctx-limits");
        var pack = await CtPackAsync(f, f.Gina, ContextLayers.Workspace, ws, "limits");
        var big = await Throws<InvalidArgumentException>(() => CtItemAsync(f, f.Gina, pack.Pack.Id, "big.md", new string('a', 262_145)));
        var paths = new List<string?>();
        foreach (var path in new[] { "../x", "/x", "a\\b" })
            paths.Add((await Throws<ValidationException>(() => CtItemAsync(f, f.Gina, pack.Pack.Id, path, "x")))?.Reason);
        Task<ContextPackView> Pack(string name, string mcp) =>
            f.As(f.Gina, m => m.Send(new SaveContextPackCommand(null, ContextLayers.Workspace, ws, name, "", "", false, mcp)).AsTask());
        var badName = await Throws<ValidationException>(() => Pack("Bad Name", ""));
        var badServer = await Throws<ValidationException>(() => Pack("good-name", "Bad_Server"));
        var newline = await Throws<ValidationException>(() => Pack("abc\n", ""));
        var titleLines = await Throws<ValidationException>(() => CtItemAsync(f, f.Gina, pack.Pack.Id, "t.md", "x", title: "two\nlines"));
        var longQuery = await Throws<ValidationException>(() => f.As(f.Gina, m => m.Query(new SearchContextQuery(ws, new string('q', 2001), 6)).AsTask()));
        var taken = await Throws<ConflictException>(() => Pack(pack.Pack.Name, ""));
        await CtItemAsync(f, f.Gina, pack.Pack.Id, "same.md", "x");
        var pathTaken = await Throws<ConflictException>(() => CtItemAsync(f, f.Gina, pack.Pack.Id, "same.md", "y"));
        return Expect(big?.Reason == "KNOWLEDGE_CONTEXT_LIMIT", $"big content: {big?.Reason}")
            ?? Expect(paths.All(r => r == "VALIDATION_FAILED"), "paths " + string.Join(',', paths))
            ?? Expect(badName?.Reason == "VALIDATION_FAILED" && badServer?.Reason == "VALIDATION_FAILED", $"name {badName?.Reason}, server {badServer?.Reason}")
            ?? Expect(newline is not null && titleLines is not null && longQuery is not null, $"newline name {newline is null}, title {titleLines is null}, query {longQuery is null}")
            ?? Expect(taken?.Reason == "KNOWLEDGE_CONTEXT_NAME_TAKEN" && pathTaken?.Reason == "KNOWLEDGE_CONTEXT_PATH_TAKEN", $"taken {taken?.Reason} {pathTaken?.Reason}");
    }

    private static async Task<string?> CtSettings(RunsFixture f)
    {
        var before = await f.As(f.Frank, m => m.Query(new GetContextSettingsQuery()).AsTask());
        var member = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new SetContextSettingsCommand(before with { SharedTokens = 10 })).AsTask()));
        var saved = await CtWithSettingsAsync(f, s => s with { SharedTokens = 777 }, () => f.As(f.Frank, m => m.Query(new GetContextSettingsQuery()).AsTask()));
        var invalid = await Throws<ValidationException>(() => f.As(f.Gina, m => m.Send(new SetContextSettingsCommand(before with { SummaryTokens = 10 })).AsTask(), true));
        var after = await f.As(f.Frank, m => m.Query(new GetContextSettingsQuery()).AsTask());
        return Expect(member is not null, "a member changed context settings")
            ?? Expect(saved.SharedTokens == 777, $"admin change not visible: {saved.SharedTokens}")
            ?? Expect(invalid?.Metadata.ContainsKey("summary_tokens") == true, "summary_tokens 10 accepted")
            ?? Expect(after == before, "settings not restored");
    }

    private static async Task<string?> CtWriterSync(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "ctx-writer");
        var pack = (await CtPackAsync(f, f.Gina, ContextLayers.Workspace, ws, "writer")).Pack.Id;
        var connector = await CtConnectorAsync(f, ws, pack);
        var writer = f.Get<IContextWriter>();
        var reads = 0;
        ConnectorDocument Doc(string path, string version, string text, string media = "text/markdown") =>
            new(path, Path.GetFileName(path), media, version, _ => { reads++; return Task.FromResult(Encoding.UTF8.GetBytes(text)); });
        async Task<ConnectorSourceRow?> Existing(string path) => (await writer.ConnectorItemsAsync(pack, connector, 100, CancellationToken.None)).FirstOrDefault(r => r.ExternalId == path);
        Task<DocumentSync> Sync(ConnectorDocument d, ConnectorSourceRow? e) => writer.SyncAsync(pack, connector, f.Gina, d, e, CancellationToken.None);
        var added = await Sync(Doc("docs/a.md", "1", "Alpha"), null);
        var sameVersion = await Sync(Doc("docs/a.md", "1", "Alpha"), await Existing("docs/a.md"));
        var readsAfterSame = reads;
        var newVersion = await Sync(Doc("docs/a.md", "2", "Alpha"), await Existing("docs/a.md"));
        var bumped = await Existing("docs/a.md");
        var updated = await Sync(Doc("docs/a.md", "3", "Alpha two"), await Existing("docs/a.md"));
        await CtItemAsync(f, f.Gina, pack, "docs/manual.md", "Hand written.");
        var taken = await Throws<ConflictException>(() => Sync(Doc("docs/manual.md", "1", "From the source"), null));
        var readsBeforeImage = reads;
        var image = await Sync(Doc("logo.png", "1", "png", "image/png"), null);
        return Expect(added.Outcome == DocumentOutcome.Added && sameVersion.Outcome == DocumentOutcome.Unchanged && readsAfterSame == 1, $"add/same {added.Outcome} {sameVersion.Outcome} reads {readsAfterSame}")
            ?? Expect(newVersion.Outcome == DocumentOutcome.Unchanged && bumped?.Version == "2", $"same content {newVersion.Outcome} version {bumped?.Version}")
            ?? Expect(updated.Outcome == DocumentOutcome.Updated, $"new content {updated.Outcome}")
            ?? Expect(taken?.Reason == "KNOWLEDGE_CONTEXT_PATH_TAKEN", $"manual path: {taken?.Reason}")
            ?? Expect(image.Outcome == DocumentOutcome.Unsupported && reads == readsBeforeImage, $"image {image.Outcome}, reads {reads - readsBeforeImage}")
            ?? await CtWriterDeleteAsync(f, writer, pack, connector, added.SourceId!.Value);
    }

    private static async Task<string?> CtWriterDeleteAsync(RunsFixture f, IContextWriter writer, Guid pack, Guid connector, Guid item)
    {
        var first = await writer.DeleteAsync(pack, connector, item, CancellationToken.None);
        var second = await writer.DeleteAsync(pack, connector, item, CancellationToken.None);
        var kept = await writer.SyncAsync(pack, connector, f.Gina, new ConnectorDocument("docs/b.md", "b.md", "text/plain", "1",
            _ => Task.FromResult("Beta"u8.ToArray())), null, CancellationToken.None);
        var detached = await writer.DetachAsync(pack, connector, CancellationToken.None);
        var live = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.context_items WHERE id = @id AND deleted_at IS NULL AND connector_id IS NULL",
            ("id", kept.SourceId!.Value));
        return Expect(first && !second, $"delete {first} then {second}") ?? Expect(detached >= 1 && live == 1, $"detach {detached}, live {live}");
    }

    private static async Task<Guid> CtConnectorAsync(RunsFixture f, Guid ws, Guid pack)
    {
        var id = Guid.CreateVersion7();
        await ExecAsync(f.Connection, """
            INSERT INTO knowledge.connectors (id, workspace_id, kind, scope, name, created_by, created_at, updated_at, target, context_pack_id)
            VALUES (@id, @ws, 'push', 'workspace', 'Context push', @by, now(), now(), 'context', @pack)
            """, ("id", id), ("ws", ws), ("by", f.Gina), ("pack", pack));
        return id;
    }
}
