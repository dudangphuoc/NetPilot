using Copilot.Cqrs;
using Copilot.Modules.Knowledge.Commands;
using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Knowledge.Stores;
using Copilot.Security;
using Npgsql;

namespace Copilot.Scenarios;

public static partial class KnowledgeScenarios
{
    private static async Task<string?> StoreMove(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "move");
        var policy = await IngestAsync(f, ws, null, "nghi-phep.txt", Policy);
        var contract = await IngestAsync(f, ws, null, "hop-dong.txt", "Hợp đồng số HD-55 có giá trị 900 triệu đồng, ký với công ty Hải Âu.");
        await ExecAsync(f.Connection, "DELETE FROM knowledge.packs WHERE source_id = @id", ("id", contract));
        var external = "copilot_ext_" + Guid.CreateVersion7().ToString("N")[..12];
        await ExecAsync(f.Connection, $"CREATE DATABASE {external}");
        try
        {
            return await MoveAndCheckAsync(f, ws, new NpgsqlConnectionStringBuilder(f.Connection) { Database = external }.ConnectionString, policy, contract);
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await ExecAsync(f.Connection, $"DROP DATABASE IF EXISTS {external} WITH (FORCE)");
        }
    }

    private static async Task<string?> MoveAndCheckAsync(RunsFixture f, Guid ws, string cs, Guid policy, Guid contract)
    {
        var store = await f.As(f.Gina, m => m.Send(new SaveStoreCommand(null, null, "Postgres ngoài", "pgvector", "", "", cs, false)).AsTask(), true);
        var test = await f.As(f.Gina, m => m.Query(new TestStoreQuery(null, store.Id)).AsTask(), true);
        var started = await f.As(f.Gina, m => m.Send(new SetWorkspaceStoreCommand(ws, store.Id)).AsTask());
        var busy = await Throws<ConflictException>(() => f.As(f.Gina, m => m.Send(new SetWorkspaceStoreCommand(ws, StoreKinds.BuiltinId)).AsTask()));
        while (await f.Get<StoreMover>().RunOnceAsync(CancellationToken.None)) { }
        var view = await f.As(f.Gina, m => m.Query(new GetWorkspaceStoreQuery(ws)).AsTask());
        var kept = await f.As(f.Gina, m => m.Send(new SetWorkspaceStoreCommand(ws, store.Id)).AsTask());
        var builtinLeft = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.chunk_vectors WHERE workspace_id = @ws", ("ws", ws));
        var moved = await ScalarAsync(cs, "SELECT count(*) FROM copilot_knowledge.chunk_vectors WHERE workspace_id = @ws", ("ws", ws));
        var repacked = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.packs WHERE source_id = @id", ("id", contract));
        var search = await f.Get<KnowledgeSearch>().SearchAsync(ws, f.Gina, null, "Được nghỉ phép bao nhiêu ngày một năm?", 3, CancellationToken.None);
        var detail = await f.As(f.Gina, m => m.Query(new GetSourceQuery(ws, contract)).AsTask());
        var later = await IngestAsync(f, ws, null, "ghi-chu.txt", "Kho hàng Hải Âu mở cửa lúc 7 giờ sáng.");
        const string count = "SELECT count(*) FROM copilot_knowledge.chunk_vectors WHERE workspace_id = @ws AND source_id = @id";
        var afterIngest = await ScalarAsync(cs, count, ("ws", ws), ("id", later));
        await f.As(f.Gina, m => m.Send(new DeleteSourceCommand(ws, policy)).AsTask());
        var afterDelete = await ScalarAsync(cs, count, ("ws", ws), ("id", policy));
        return Expect(test.Ok, "test store: " + test.Error)
            ?? Expect(started is { State: "migrating", SourcesTotal: 2 } && busy is not null, $"start {started.State} {started.SourcesTotal}, busy {busy is not null}")
            ?? Expect(view.Status.State == "active" && view.Status.StoreId == store.Id && view.Status.SourcesDone == 2 && kept.State == "active",
                $"after move {view.Status.State} {view.Status.Error}, choosing it again {kept.State}")
            ?? Expect(builtinLeft == 0 && moved == view.Status.Chunks && moved > 0, $"builtin {builtinLeft}, external {moved}, sources {view.Status.Chunks}")
            ?? Expect(repacked == 1, "the source without a pack was not exported into a pack")
            ?? Expect(search.Hits.FirstOrDefault() is { SourceName: "nghi-phep.txt" }, $"search after move: {search.Hits.FirstOrDefault()?.SourceName}")
            ?? Expect(detail.Chunks.Count > 0 && detail.Chunks[0].Embedding.Length == EmbeddingClient.Dimensions, "chunks of a moved source")
            ?? Expect(afterIngest > 0 && afterDelete == 0, $"new source in external {afterIngest}, deleted source left {afterDelete}");
    }

    private static async Task<string?> StoreMoveRefusesEmptyExport(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "empty-export");
        var source = await IngestAsync(f, ws, null, "mat.txt", "Tài liệu sẽ mất vector trước khi chuyển store.");
        await ExecAsync(f.Connection, "DELETE FROM knowledge.packs WHERE source_id = @id; DELETE FROM knowledge.chunk_vectors WHERE workspace_id = @ws AND source_id = @id",
            ("id", source), ("ws", ws));
        var external = "copilot_ext_" + Guid.CreateVersion7().ToString("N")[..12];
        await ExecAsync(f.Connection, $"CREATE DATABASE {external}");
        try
        {
            var cs = new NpgsqlConnectionStringBuilder(f.Connection) { Database = external }.ConnectionString;
            var store = await f.As(f.Gina, m => m.Send(new SaveStoreCommand(null, null, "Ngoài 2", "pgvector", "", "", cs, false)).AsTask(), true);
            await f.As(f.Gina, m => m.Send(new SetWorkspaceStoreCommand(ws, store.Id)).AsTask());
            while (await f.Get<StoreMover>().RunOnceAsync(CancellationToken.None)) { }
            var view = await f.As(f.Gina, m => m.Query(new GetWorkspaceStoreQuery(ws)).AsTask());
            var packs = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.packs WHERE source_id = @id", ("id", source));
            return Expect(view.Status is { State: "failed" } && view.Status.Error.Contains("KNOWLEDGE_STORE_MOVE", StringComparison.Ordinal),
                    $"state {view.Status.State}: {view.Status.Error}")
                ?? Expect(view.Status.StoreId == StoreKinds.BuiltinId && view.Status.TargetStoreId == store.Id, "failed move lost its store or target")
                ?? Expect(packs == 0, "an empty chunk pack was written");
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await ExecAsync(f.Connection, $"DROP DATABASE IF EXISTS {external} WITH (FORCE)");
        }
    }

    private static async Task<string?> QuotaBlocks(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "quota");
        await f.As(f.Gina, m => m.Send(new SetQuotaCommand(ws, 1, 0, false)).AsTask(), true);
        var big = string.Join("\n\n", Enumerable.Range(1, 4).Select(i => $"Đoạn {i}: " + string.Concat(Enumerable.Repeat($"nội dung dài số {i}. ", 90))));
        var tooBig = await EnqueueAsync(f, ws, null, "dai.txt", big);
        var bigError = await ProcessAsync(f, tooBig);
        var small = await IngestAsync(f, ws, null, "ngan.txt", "Một đoạn ngắn.");
        var blocked = await Throws<ResourceExhaustedException>(() => EnqueueAsync(f, ws, null, "them.txt", "Thêm một đoạn."));
        var view = await f.As(f.Gina, m => m.Query(new GetWorkspaceStoreQuery(ws)).AsTask());
        await f.As(f.Gina, m => m.Send(new SetQuotaCommand(ws, 0, 0, true)).AsTask(), true);
        var cleared = await f.As(f.Gina, m => m.Query(new GetWorkspaceStoreQuery(ws)).AsTask());
        var denied = await Throws<ForbiddenException>(() => f.As(f.Gina, m => m.Send(new SetQuotaCommand(ws, 5, 0, false)).AsTask()));
        return Expect(bigError.StartsWith("KNOWLEDGE_QUOTA", StringComparison.Ordinal), $"oversized source: '{bigError}'")
            ?? Expect(small != Guid.Empty && blocked?.Reason == "KNOWLEDGE_QUOTA", $"add at the limit: {blocked?.Reason}")
            ?? Expect(view.Quota.MaxChunks == 1 && view.WorkspaceQuota is { MaxChunks: 1 } && view.Status.Chunks == 1, $"status chunks {view.Status.Chunks}")
            ?? Expect(cleared.WorkspaceQuota is null && cleared.Quota.MaxChunks == 0, "clearing the workspace quota")
            ?? Expect(denied is not null, "a workspace admin changed a quota");
    }

    private static async Task<string?> PrivateHost(RunsFixture f)
    {
        string[] hosts = ["127.0.0.1", "localhost", "169.254.169.254", "10.1.2.3", "192.168.1.5,db.example.com", "[::1]", "[64:ff9b::a00:1]", "[2002:c0a8:105::1]", "[::ffff:127.0.0.1]", "[::a00:1]"];
        List<string> leaked = [];
        foreach (var host in hosts)
        {
            var e = await Throws<InvalidArgumentException>(() => f.As(f.Gina, m => m.Send(new SaveStoreCommand(f.Workspace, null, "Riêng", "pgvector", "", "",
                $"Host={host};Database=kb;Username=kb;Password=kb-password-123", false)).AsTask()));
            if (e?.Reason != "KNOWLEDGE_STORE_HOST") leaked.Add(host + "=" + (e?.Reason ?? "accepted"));
        }
        var member = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new SaveStoreCommand(f.Workspace, null, "Riêng", "pgvector", "", "",
            "Host=db.example.com;Database=kb;Username=kb;Password=kb-password-123", false)).AsTask()));
        var instance = await f.As(f.Gina, m => m.Send(new SaveStoreCommand(null, null, "Nội bộ", "pgvector", "", "",
            "Host=127.0.0.1;Database=kb;Username=kb;Password=kb-password-123", false)).AsTask(), true);
        var main = await Throws<InvalidArgumentException>(() => f.As(f.Gina, m => m.Send(new SaveStoreCommand(null, null, "Chính", "pgvector", "", "", f.Connection,
            false)).AsTask(), true));
        var other = await WorkspaceAsync(f, "other-store");
        var foreign = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Send(new DeleteStoreCommand(other, instance.Id)).AsTask()));
        await f.As(f.Gina, m => m.Send(new DeleteStoreCommand(null, instance.Id)).AsTask(), true);
        return Expect(leaked.Count == 0, "private hosts accepted: " + string.Join(", ", leaked))
            ?? Expect(member is not null, "a member saved a workspace store")
            ?? Expect(instance.Endpoint == "127.0.0.1:5432/kb" && foreign is not null, $"instance store {instance.Endpoint}")
            ?? Expect(main?.Reason == "KNOWLEDGE_STORE_SAME_LOCATION", $"a store pointing at the main database: {main?.Reason}");
    }

    private static async Task<string?> SecretHidden(RunsFixture f)
    {
        const string password = "Sup3r-Secret-Pa55word-91";
        var cs = $"Host=db.example.com;Port=5432;Database=kb;Username=kb;Password={password}";
        var saved = await f.As(f.Gina, m => m.Send(new SaveStoreCommand(null, null, "Bí mật", "pgvector", "", "kb_schema", cs, false)).AsTask(), true);
        var renamed = await f.As(f.Gina, m => m.Send(new SaveStoreCommand(null, saved.Id, "Đổi tên", "pgvector", saved.Endpoint, "kb_schema", "", false)).AsTask(), true);
        var listed = await f.As(f.Gina, m => m.Query(new ListStoresQuery(null)).AsTask(), true);
        var mine = await f.As(f.Gina, m => m.Query(new ListStoresQuery(f.Workspace)).AsTask());
        var config = await f.Get<VectorStoreRegistry>().LoadAsync(saved.Id, CancellationToken.None);
        var opened = f.Get<SecretBox>().Open(config.Secret!, config.KeyVersion!.Value, saved.Id);
        var raw = System.Text.Encoding.UTF8.GetString(config.Secret!);
        var builtin = await f.As(f.Gina, m => m.Send(new SaveStoreCommand(null, StoreKinds.BuiltinId, "Postgres (built-in)", "builtin", "", "", "", true)).AsTask(), true);
        var undeletable = await Throws<PreconditionException>(() => f.As(f.Gina, m => m.Send(new DeleteStoreCommand(null, StoreKinds.BuiltinId)).AsTask(), true));
        await f.As(f.Gina, m => m.Send(new DeleteStoreCommand(null, saved.Id)).AsTask(), true);
        var everything = string.Join("\n", new object[] { saved, renamed }.Concat(listed).Concat(mine).Select(o => o.ToString()));
        return Expect(!everything.Contains(password, StringComparison.Ordinal) && !everything.Contains("Password", StringComparison.OrdinalIgnoreCase), "a store row exposes the secret")
            ?? Expect(saved.SecretHint == "kb@db.example.com" && renamed.SecretHint == saved.SecretHint && saved.Endpoint == "db.example.com:5432/kb", $"hint {saved.SecretHint}")
            ?? Expect(opened == cs && !raw.Contains(password, StringComparison.Ordinal), "the sealed secret was not kept or is stored in clear")
            ?? Expect(renamed.Name == "Đổi tên" && builtin.IsDefault && undeletable is not null, "builtin store: default toggle or delete guard");
    }

    private static async Task<Guid> WorkspaceAsync(RunsFixture f, string slug)
    {
        var id = Guid.CreateVersion7();
        await ExecAsync(f.Connection, """
            INSERT INTO iam.workspaces (id, slug, name, created_at) VALUES (@id, @slug, @slug, now());
            INSERT INTO iam.members (workspace_id, user_id, role, created_at) VALUES (@id, @gina, 'admin', now()), (@id, @frank, 'member', now());
            """, ("id", id), ("slug", slug + "-" + id.ToString("N")[..8]), ("gina", f.Gina), ("frank", f.Frank));
        return id;
    }

    private static async Task ExecAsync(string connection, string sql, params (string Name, object Value)[] args)
    {
        await using var conn = new NpgsqlConnection(connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<long> ScalarAsync(string connection, string sql, params (string Name, object Value)[] args)
    {
        await using var conn = new NpgsqlConnection(connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }
}
