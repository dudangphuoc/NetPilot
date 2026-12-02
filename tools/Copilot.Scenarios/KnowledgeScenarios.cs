using Copilot.Data;
using Copilot.Harness.Testing;
using Copilot.Modules.Files.Commands;
using Copilot.Modules.Knowledge.Commands;
using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Modules.Knowledge.Stores;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Scenarios;

public static partial class KnowledgeScenarios
{
    private const string Policy = """
        Quy định nghỉ phép của công ty Sao Mai.

        Nhân viên chính thức được nghỉ phép năm 14 ngày. Đơn nghỉ phép gửi cho trưởng phòng trước 3 ngày làm việc.

        Phòng Nhân sự do chị Lan phụ trách duyệt các trường hợp nghỉ dài hơn 5 ngày liên tiếp.
        """;

    private const string Graph = """
        {"entities":[{"name":"Sao Mai","type":"organization"},{"name":"Phòng Nhân sự","type":"organization"},{"name":"Lan","type":"person"}],
         "relations":[{"from":"Lan","type":"phụ trách","to":"Phòng Nhân sự"},{"from":"Phòng Nhân sự","type":"thuộc","to":"Sao Mai"}]}
        """;

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("knowledge_ingest_search_graph_delete", () => IngestSearch(f));
        yield return new("knowledge_thread_attachments_stay_in_thread", () => ThreadScope(f));
        yield return new("knowledge_private_sources_stay_with_owner", () => PrivateScope(f));
        yield return new("knowledge_instance_wide_sources_searched_everywhere", () => InstanceScope(f));
        yield return new("knowledge_store_move_builtin_to_external_pgvector", () => StoreMove(f));
        yield return new("knowledge_store_move_refuses_empty_export", () => StoreMoveRefusesEmptyExport(f));
        yield return new("knowledge_quota_blocks_ingest", () => QuotaBlocks(f));
        yield return new("knowledge_workspace_store_rejects_private_host", () => PrivateHost(f));
        yield return new("knowledge_store_secret_never_returned", () => SecretHidden(f));
        foreach (var s in S3ConnectorScenarios(f)) yield return s;
        foreach (var s in GitConnectorScenarios(f)) yield return s;
        foreach (var s in WebConnectorScenarios(f)) yield return s;
        foreach (var s in CoreConnectorScenarios(f)) yield return s;
        foreach (var s in ContextScenarios(f)) yield return s;
        foreach (var s in ContextConnectorScenarios(f)) yield return s;
        foreach (var s in ContextRunScenarios(f)) yield return s;
    }

    private static Task<Guid> IngestAsync(RunsFixture f, Guid? thread, string name, string text, bool isPrivate = false, bool instanceWide = false) =>
        IngestAsync(f, f.Workspace, thread, name, text, isPrivate, instanceWide);

    private static async Task<Guid> IngestAsync(RunsFixture f, Guid workspace, Guid? thread, string name, string text, bool isPrivate = false,
        bool instanceWide = false)
    {
        var id = await EnqueueAsync(f, workspace, thread, name, text, isPrivate, instanceWide);
        var error = await ProcessAsync(f, id);
        return error.Length == 0 ? id : throw new InvalidOperationException($"{name}: {error}");
    }

    private static async Task<Guid> EnqueueAsync(RunsFixture f, Guid workspace, Guid? thread, string name, string text, bool isPrivate = false,
        bool instanceWide = false)
    {
        var file = await f.As(f.Gina, m => m.Send(new UploadFileCommand(workspace, name, "text/plain", System.Text.Encoding.UTF8.GetBytes(text))).AsTask());
        return thread is { } t
            ? await f.Get<KnowledgeStore>().EnqueueAsync(workspace, t, file, f.Gina, CancellationToken.None)
            : await f.As(f.Gina, m => m.Send(new AddSourceCommand(workspace, file.Id, isPrivate, instanceWide)).AsTask(), instanceWide);
    }

    private static async Task<string> ProcessAsync(RunsFixture f, Guid id)
    {
        while (true)
        {
            ClaimedSource claimed;
            await using (var scope = f.Get<IServiceScopeFactory>().CreateAsyncScope())
                claimed = await scope.ServiceProvider.GetRequiredService<IWriteSession>().ClaimSourceAsync(TimeProvider.System.GetUtcNow(), int.MaxValue,
                        CancellationToken.None)
                    ?? throw new InvalidOperationException("source was not queued");
            f.Model.Current = new ScriptedChatClient(ScriptedTurn.Say(claimed.Id == id ? Graph : "{}"));
            var error = "";
            try { await f.Get<SourceProcessor>().RunAsync(claimed, CancellationToken.None); }
            catch (InvalidOperationException e) { error = e.Message; }
            await using (var scope = f.Get<IServiceScopeFactory>().CreateAsyncScope())
                await scope.ServiceProvider.GetRequiredService<IWriteSession>().FinishSourceAsync(claimed.Id, error.Length == 0 ? "ready" : "failed", error,
                    TimeProvider.System.GetUtcNow(), CancellationToken.None);
            if (claimed.Id == id) return error;
        }
    }

    private static async Task<string?> IngestSearch(RunsFixture f)
    {
        var id = await IngestAsync(f, null, "nghi-phep.txt", Policy);
        var detail = await f.As(f.Gina, m => m.Query(new GetSourceQuery(f.Workspace, id)).AsTask());
        var search = await f.As(f.Erin, m => m.Query(new SearchKnowledgeQuery(f.Workspace, "Được nghỉ phép bao nhiêu ngày một năm?", 3)).AsTask());
        var graph = await f.As(f.Erin, m => m.Query(new GetGraphQuery(f.Workspace, 100, [], "", null, "")).AsTask());
        var focus = await f.As(f.Erin, m => m.Query(new GetGraphQuery(f.Workspace, 100, ["person"], "", id, "lan")).AsTask());
        await f.As(f.Gina, m => m.Send(new ReprocessSourceCommand(f.Workspace, id)).AsTask());
        await ProcessAsync(f, id);
        var again = await f.As(f.Gina, m => m.Query(new GetSourceQuery(f.Workspace, id)).AsTask());
        var model = f.Get<EmbeddingClient>().Model;
        var hashes = TextChunker.Split(Policy)
            .Select(c => Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(model + "\n" + c)))).ToArray();
        var reused = await f.Get<IVectorIndex>().ReusableEmbeddingsAsync(f.Workspace, hashes, CancellationToken.None);
        await f.As(f.Gina, m => m.Send(new DeleteSourceCommand(f.Workspace, id)).AsTask());
        var after = await f.As(f.Erin, m => m.Query(new SearchKnowledgeQuery(f.Workspace, "nghỉ phép", 3)).AsTask());
        var graphAfter = await f.As(f.Erin, m => m.Query(new GetGraphQuery(f.Workspace, 100, [], "", null, "")).AsTask());
        return Expect(detail.Source is { Status: "ready", Entities: 3, Relations: 2 } && detail.Chunks.Count >= 1, $"source {detail.Source.Status} {detail.Source.Entities}/{detail.Source.Relations}")
            ?? Expect(detail.Chunks[0].Embedding.Length == EmbeddingClient.Dimensions, "embedding dims")
            ?? Expect(search.Hits.FirstOrDefault() is { SourceName: "nghi-phep.txt", Score: > 0.4 } h && h.Text.Contains("14 ngày", StringComparison.Ordinal), $"top hit {search.Hits.FirstOrDefault()?.Score}")
            ?? Expect(graph.Edges.Any(e => e.From == "lan" && e.Type == "phụ trách" && e.To == "phòng nhân sự")
                && graph.Nodes.Any(n => n is { Key: "lan", Name: "Lan", Degree: >= 1 }) && graph.Types.Any(t => t is { Type: "person", Count: >= 1 }),
                $"graph edges {graph.Edges.Count}")
            ?? Expect(focus.Nodes.FirstOrDefault()?.Key == "lan" && focus.Nodes.Any(n => n.Key == "sao mai"), $"focus nodes {focus.Nodes.Count}")
            ?? Expect(again.Source is { Entities: 3, Relations: 2 } && again.Chunks.Count == detail.Chunks.Count
                && again.Chunks.Zip(detail.Chunks).All(p => p.First.Embedding.AsSpan().SequenceEqual(p.Second.Embedding)) && hashes.All(reused.ContainsKey),
                "reprocessing did not reuse the stored embeddings")
            ?? Expect(after.Hits.All(x => x.SourceId != id) && graphAfter.Edges.All(e => e.SourceId != id), "deleted source still searchable");
    }

    private static async Task<string?> ThreadScope(RunsFixture f)
    {
        var threadA = Guid.NewGuid();
        var id = await IngestAsync(f, threadA, "hop-dong.txt", "Hợp đồng số HD-2026-77 có giá trị 500 triệu đồng, ký với công ty Bình Minh.");
        var search = f.Get<KnowledgeSearch>();
        var inA = await search.SearchAsync(f.Workspace, f.Gina, threadA, "giá trị hợp đồng HD-2026-77", 5, CancellationToken.None);
        var inB = await search.SearchAsync(f.Workspace, f.Gina, Guid.NewGuid(), "giá trị hợp đồng HD-2026-77", 5, CancellationToken.None);
        var list = (await f.As(f.Gina, m => m.Query(new ListSourcesQuery(f.Workspace, "workspace")).AsTask())).Sources;
        return Expect(inA.Hits.Any(h => h.SourceId == id), "attachment not found in its own thread")
            ?? Expect(inB.Hits.All(h => h.SourceId != id), "attachment leaked into another thread")
            ?? Expect(list.All(s => s.Id != id), "thread attachment listed in the workspace knowledge base");
    }

    private static async Task<string?> PrivateScope(RunsFixture f)
    {
        var id = await IngestAsync(f, null, "ghi-chu-rieng.txt", "Mã kho riêng của Gina là KHO-9911, chỉ Gina dùng.", isPrivate: true);
        var search = f.Get<KnowledgeSearch>();
        var owner = await search.SearchAsync(f.Workspace, f.Gina, null, "mã kho riêng KHO-9911", 5, CancellationToken.None);
        var other = await search.SearchAsync(f.Workspace, f.Erin, null, "mã kho riêng KHO-9911", 5, CancellationToken.None);
        var shared = await f.As(f.Gina, m => m.Query(new ListSourcesQuery(f.Workspace, "workspace")).AsTask());
        var priv = await f.As(f.Gina, m => m.Query(new ListSourcesQuery(f.Workspace, "private")).AsTask());
        var mine = await f.As(f.Erin, m => m.Query(new ListSourcesQuery(f.Workspace, "private", Mine: true)).AsTask());
        var steal = await Throws<Copilot.Cqrs.ForbiddenException>(() => f.As(f.Frank, m => m.Send(new DeleteSourceCommand(f.Workspace, id)).AsTask()));
        return Expect(owner.Hits.Any(h => h.SourceId == id), "owner cannot find their private document")
            ?? Expect(other.Hits.All(h => h.SourceId != id), "private document leaked to another member")
            ?? Expect(shared.Sources.All(s => s.Id != id) && priv.Sources.Any(s => s.Id == id && s.OwnerUserId == f.Gina) && priv.Counts.Private >= 1, "listing by scope")
            ?? Expect(mine.Sources.All(s => s.Id != id), "another member lists it as theirs")
            ?? Expect(steal is not null, "a viewer deleted someone's private document");
    }

    private static async Task<string?> InstanceScope(RunsFixture f)
    {
        var file = await f.As(f.Frank, m => m.Send(new UploadFileCommand(f.Workspace, "x.txt", "text/plain", "x"u8.ToArray())).AsTask());
        var denied = await Throws<Copilot.Cqrs.ForbiddenException>(() => f.As(f.Gina, m => m.Send(new AddSourceCommand(f.Workspace, file.Id, false, true)).AsTask()));
        var id = await IngestAsync(f, null, "ve-tac-gia.txt", "Copilot do kỹ sư Minh Khôi xây dựng, mã dự án PEP-4417.", instanceWide: true);
        var other = Guid.CreateVersion7();
        await using (var conn = new Npgsql.NpgsqlConnection(f.Connection))
        {
            await conn.OpenAsync();
            await using var cmd = new Npgsql.NpgsqlCommand("INSERT INTO iam.workspaces (id, slug, name, created_at) VALUES (@id, @slug, 'Other', now())", conn);
            cmd.Parameters.AddWithValue("id", other);
            cmd.Parameters.AddWithValue("slug", "other-" + other.ToString("N")[..8]);
            await cmd.ExecuteNonQueryAsync();
        }
        var elsewhere = await f.Get<KnowledgeSearch>().SearchAsync(other, f.Erin, null, "ai xây dựng Copilot, mã dự án PEP-4417", 5, CancellationToken.None);
        var shared = await f.As(f.Gina, m => m.Query(new ListSourcesQuery(f.Workspace, "workspace")).AsTask());
        var instance = await f.As(f.Gina, m => m.Query(new ListSourcesQuery(f.Workspace, "instance")).AsTask());
        return Expect(denied is not null, "a workspace admin made an instance-wide source")
            ?? Expect(elsewhere.Hits.Any(h => h.SourceId == id), "instance-wide source not found from another workspace")
            ?? Expect(shared.Sources.All(s => s.Id != id), "instance-wide source listed in the workspace base")
            ?? Expect(instance.Sources.Any(s => s.Id == id && s.InstanceWide) && instance.Counts.Instance >= 1, "listing under instance");
    }

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
