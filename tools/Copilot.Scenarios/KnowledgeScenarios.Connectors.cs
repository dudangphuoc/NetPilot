using System.Net;
using System.Text;
using Copilot.Cqrs;
using Copilot.Modules.Knowledge.Commands;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Modules.Knowledge.Stores;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Scenarios;

public static partial class KnowledgeScenarios
{
    private static readonly Dictionary<string, string> NoConfig = [];

    private static IEnumerable<Scenario> CoreConnectorScenarios(RunsFixture f)
    {
        yield return new("knowledge_connector_push_upsert_skip_update_delete", () => CxPushFlow(f));
        yield return new("knowledge_connector_push_requires_permission", () => CxPushPermission(f));
        yield return new("knowledge_connector_secret_never_returned", () => CxSecretHidden(f));
        yield return new("knowledge_connector_rejects_private_host", () => CxPrivateHost(f));
        yield return new("knowledge_connector_cron_schedule", () => Task.FromResult(CxCron()));
        yield return new("knowledge_connector_claim_rotates_workspaces", () => CxClaimRotation(f));
        yield return new("knowledge_connector_delete_purges_or_detaches", () => CxDeletePurge(f));
        yield return new("knowledge_connector_quota_stops_push", () => CxQuota(f));
        yield return new("knowledge_connector_git_end_to_end_mirror", () => CxGitMirror(f));
        yield return new("knowledge_connector_run_now_and_history", () => CxRunNow(f));
    }

    private static ConnectorDraft CxDraft(string name, string kind, IReadOnlyDictionary<string, string> config, string scope = "workspace", string secret = "",
        string cron = "", Guid? id = null, bool keepDeleted = false) =>
        new(id, name, kind, scope, config, secret, cron, "UTC", true, keepDeleted, 0);

    private static Task<ConnectorView> CxSaveAsync(RunsFixture f, Guid user, Guid ws, ConnectorDraft draft, bool admin = false) =>
        f.As(user, m => m.Send(new SaveConnectorCommand(ws, draft)).AsTask(), admin);

    private static Task<DocumentUpsert> CxPushAsync(RunsFixture f, Guid user, Guid ws, Guid connector, string id, string version, string text) =>
        f.As(user, m => m.Send(new UpsertDocumentCommand(ws, connector, id, version, Path.GetFileName(id), "", Encoding.UTF8.GetBytes(text))).AsTask());

    private static async Task<string?> CxPushFlow(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "push");
        var push = await CxSaveAsync(f, f.Gina, ws, CxDraft("Đẩy", ConnectorKinds.Push, NoConfig));
        const string files = "SELECT count(*) FROM files.files WHERE user_id = @u";
        var added = await CxPushAsync(f, f.Gina, ws, push.Id, "docs/a.md", "v1", "Tài liệu A bản một.");
        var first = await CxSourceAsync(f, ws, added.SourceId);
        var filesBefore = await ScalarAsync(f.Connection, files, ("u", f.Gina));
        var same = await CxPushAsync(f, f.Gina, ws, push.Id, "docs/a.md", "v1", "khác nhưng cùng version");
        var filesAfter = await ScalarAsync(f.Connection, files, ("u", f.Gina));
        var bumped = await CxPushAsync(f, f.Gina, ws, push.Id, "docs/a.md", "v2", "Tài liệu A bản một.");
        var afterBump = await CxSourceAsync(f, ws, added.SourceId);
        var changed = await CxPushAsync(f, f.Gina, ws, push.Id, "docs/a.md", "v3", "Tài liệu A bản hai.");
        var afterChange = await CxSourceAsync(f, ws, added.SourceId);
        var oldDeleted = await ScalarAsync(f.Connection, "SELECT count(*) FROM files.files WHERE id = @id AND deleted_at IS NOT NULL", ("id", first.FileId));
        var deleted = await f.As(f.Gina, m => m.Send(new DeleteDocumentCommand(ws, push.Id, "docs/a.md")).AsTask());
        var gone = await f.As(f.Gina, m => m.Query(new ListSourcesQuery(ws, "workspace")).AsTask());
        var listed = await f.As(f.Gina, m => m.Query(new ListConnectorsQuery(ws)).AsTask());
        return Expect(added.Result == "added" && first is { ExternalId: "docs/a.md", Version: "v1", ConnectorName: "Đẩy" } && first.ConnectorId == push.Id,
                $"added {added.Result} {first.ExternalId} {first.Version} {first.ConnectorName}")
            ?? Expect(same.Result == "unchanged" && filesAfter == filesBefore, $"same version {same.Result}, files {filesBefore}->{filesAfter}")
            ?? Expect(bumped.Result == "unchanged" && afterBump.Version == "v2" && afterBump.FileId == first.FileId, $"same content {bumped.Result} {afterBump.Version}")
            ?? Expect(changed.Result == "updated" && afterChange.FileId != first.FileId && afterChange.Version == "v3" && oldDeleted == 1,
                $"new content {changed.Result}, old file deleted {oldDeleted}")
            ?? Expect(deleted && gone.Sources.All(s => s.Id != added.SourceId), "DeleteDocument left the source")
            ?? Expect(listed.Any(c => c.Id == push.Id && c.Kind == "push" && c.Documents == 0), "listing the push connector");
    }

    private static async Task<SourceRow> CxSourceAsync(RunsFixture f, Guid ws, Guid id) =>
        (await f.As(f.Gina, m => m.Query(new GetSourceQuery(ws, id)).AsTask())).Source;

    private static async Task<string?> CxPushPermission(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "push-perm");
        var shared = await CxSaveAsync(f, f.Gina, ws, CxDraft("Chung", ConnectorKinds.Push, NoConfig));
        var mine = await CxSaveAsync(f, f.Gina, ws, CxDraft("Riêng Gina", ConnectorKinds.Push, NoConfig, "private"));
        var memberPush = await Throws<ForbiddenException>(() => CxPushAsync(f, f.Frank, ws, shared.Id, "x.md", "1", "x"));
        var memberCreate = await Throws<ForbiddenException>(() => CxSaveAsync(f, f.Frank, ws, CxDraft("Chung 2", ConnectorKinds.Push, NoConfig)));
        var stranger = await Throws<NotFoundException>(() => CxPushAsync(f, f.Frank, ws, mine.Id, "x.md", "1", "x"));
        var own = await CxSaveAsync(f, f.Frank, ws, CxDraft("Riêng Frank", ConnectorKinds.Push, NoConfig, "private"));
        var ownPush = await CxPushAsync(f, f.Frank, ws, own.Id, "ghi-chu.md", "1", "Ghi chú riêng của Frank.");
        var instance = await Throws<NotFoundException>(() => CxSaveAsync(f, f.Gina, ws, CxDraft("Toàn hệ thống", ConnectorKinds.Push, NoConfig, "instance")));
        var frankSees = await f.As(f.Frank, m => m.Query(new ListConnectorsQuery(ws)).AsTask());
        var source = await CxSourceAsync(f, ws, ownPush.SourceId);
        return Expect(memberPush?.Reason == "IAM_PERMISSION_DENIED" && memberCreate is not null, "a member pushed into a workspace connector")
            ?? Expect(stranger?.Reason == "KNOWLEDGE_CONNECTOR_NOT_FOUND", $"another user's private connector: {stranger?.Reason ?? "accepted"}")
            ?? Expect(ownPush.Result == "added" && source.OwnerUserId == f.Frank, "private connector documents stay private")
            ?? Expect(instance is not null, "a workspace admin made an instance connector")
            ?? Expect(frankSees.Select(c => c.Id).SequenceEqual([own.Id]), $"member lists {frankSees.Count} connectors");
    }

    private static async Task<string?> CxSecretHidden(RunsFixture f)
    {
        const string secret = "s3-Secret-Key-9876543210-abcd";
        var ws = await WorkspaceAsync(f, "conn-secret");
        var config = new Dictionary<string, string> { ["endpoint"] = "https://s3.example.com", ["bucket"] = "kb-docs", ["access_key"] = "AKSCENARIO" };
        var saved = await CxSaveAsync(f, f.Gina, ws, CxDraft("Kho S3", ConnectorKinds.S3, config, secret: secret));
        var renamed = await CxSaveAsync(f, f.Gina, ws, CxDraft("Kho S3 mới", ConnectorKinds.S3, config, id: saved.Id));
        var moved = await Throws<InvalidArgumentException>(() => CxSaveAsync(f, f.Gina, ws,
            CxDraft("Kho S3", ConnectorKinds.S3, new Dictionary<string, string>(config) { ["endpoint"] = "https://evil.example.com" }, id: saved.Id)));
        var listed = await f.As(f.Gina, m => m.Query(new ListConnectorsQuery(ws)).AsTask());
        var probe = await f.As(f.Gina, m => m.Query(new TestConnectorQuery(ws,
            CxDraft("Kho S3", ConnectorKinds.S3, new Dictionary<string, string>(config) { ["endpoint"] = "http://127.0.0.1:9" }, id: saved.Id), false)).AsTask());
        await using var conn = new Npgsql.NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new Npgsql.NpgsqlCommand("SELECT secret FROM knowledge.connectors WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("id", saved.Id);
        var raw = (byte[])(await cmd.ExecuteScalarAsync())!;
        var everything = string.Join("\n", new object[] { saved, renamed }.Concat(listed)
            .Select(o => o.ToString() + string.Join(",", ((ConnectorView)o).Config.Select(p => p.Key + "=" + p.Value))));
        return Expect(!everything.Contains(secret, StringComparison.Ordinal), "a connector view exposes the secret")
            ?? Expect(saved.HasSecret && renamed.HasSecret && saved.SecretHint == "…abcd" && renamed.SecretHint == "…abcd", $"hint {saved.SecretHint}")
            ?? Expect(raw.Length > 0 && !raw.AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(secret))
                && f.Get<SecretBox>().Open(raw, 1, saved.Id) == secret, "the secret is stored in clear or lost")
            ?? Expect(moved?.Reason == "VALIDATION_FAILED", $"moving to another host kept the secret: {moved?.Reason ?? "accepted"}")
            ?? Expect(!probe.Ok && probe.Message.StartsWith("VALIDATION_FAILED", StringComparison.Ordinal), $"testing another host with the stored secret: {probe.Ok} {probe.Message}");
    }

    private static async Task<string?> CxPrivateHost(RunsFixture f)
    {
        await using var server = new FakeHttpServer { Handler = _ => new FakeResponse(200, "ok"u8.ToArray(), "text/plain") }.Start();
        var guard = new StoreHostGuard(false, "KNOWLEDGE_CONNECTOR_HOST", "A connector");
        var check = await Throws<InvalidArgumentException>(() => guard.AddressesAsync(server.BaseUri.Host, CancellationToken.None));
        string? httpReason = null;
        using (var http = ConnectorHttp.Create(guard))
            try { await http.GetAsync(server.BaseUri); }
            catch (Exception e) { httpReason = ConnectorHttp.HostError(e)?.Reason; }
        using var open = ConnectorHttp.Create(null);
        var instance = await open.GetAsync(server.BaseUri);
        var agent = server.Headers.LastOrDefault()?["User-Agent"];
        return Expect(check?.Reason == "KNOWLEDGE_CONNECTOR_HOST" && check.Message.StartsWith("A connector", StringComparison.Ordinal), $"check {check?.Reason}")
            ?? Expect(httpReason == "KNOWLEDGE_CONNECTOR_HOST", $"guarded client reached loopback: {httpReason ?? "no error"}")
            ?? Expect(instance.StatusCode == HttpStatusCode.OK && agent == ConnectorHttp.UserAgent, $"instance client {instance.StatusCode} {agent}");
    }

    private static string? CxCron()
    {
        var weekday = ConnectorSchedule.Next("0 2 * * 1-5", "Asia/Ho_Chi_Minh", new DateTime(2026, 12, 4, 20, 0, 0, DateTimeKind.Utc));
        var quarter = ConnectorSchedule.Next("*/15 * * * *", "UTC", new DateTime(2026, 12, 4, 20, 7, 0, DateTimeKind.Utc));
        var from = new DateTimeOffset(2026, 12, 4, 20, 0, 0, TimeSpan.Zero);
        string? Reason(string cron, string tz)
        {
            try { ConnectorSchedule.Validate(cron, tz, from, 5); return null; }
            catch (InvalidArgumentException e) { return e.Reason; }
        }
        return Expect(weekday == new DateTime(2026, 12, 6, 19, 0, 0, DateTimeKind.Utc), $"weekday 02:00 → {weekday:O}")
            ?? Expect(quarter == new DateTime(2026, 12, 4, 20, 15, 0, DateTimeKind.Utc), $"*/15 → {quarter:O}")
            ?? Expect(Reason("* * * * *", "UTC") == "KNOWLEDGE_CONNECTOR_CRON", "every minute accepted")
            ?? Expect(Reason("0 2 * * *", "Mars/Olympus") == "KNOWLEDGE_CONNECTOR_CRON", "unknown time zone accepted")
            ?? Expect(Reason("0 2 * * 1-5", "Asia/Ho_Chi_Minh") is null && ConnectorSchedule.Next("", "UTC", from.UtcDateTime) is null, "valid schedule rejected");
    }

    private static async Task<Guid> CxDueAsync(RunsFixture f, Guid ws, string name)
    {
        var id = Ids.New();
        await ExecAsync(f.Connection, """
            INSERT INTO knowledge.connectors (id, workspace_id, kind, scope, name, config, created_by, next_run_at, created_at, updated_at)
            VALUES (@id, @ws, 'web', 'workspace', @name, '{"url":"https://example.com/"}', @by, now() - interval '1 day', now(), now())
            """, ("id", id), ("ws", ws), ("name", name), ("by", f.Gina));
        return id;
    }

    private static async Task<string?> CxClaimRotation(RunsFixture f)
    {
        var (a, b) = (await WorkspaceAsync(f, "claim-a"), await WorkspaceAsync(f, "claim-b"));
        HashSet<Guid> mine = [await CxDueAsync(f, a, "a1"), await CxDueAsync(f, a, "a2"), await CxDueAsync(f, b, "b1")];
        var runner = f.Get<ConnectorRunner>();
        List<ConnectorClaim> claims = [];
        while (await runner.ClaimAsync(CancellationToken.None) is { } claim) claims.Add(claim);
        var own = claims.Where(c => mine.Contains(c.ConnectorId)).ToList();
        var again = await runner.ClaimAsync(CancellationToken.None);
        var first = own.FirstOrDefault();
        var wrong = first is null ? 0 : await CxWriteAsync(f, db => db.FinishConnectorRunAsync(first.WorkspaceId, first.ConnectorId, first.RunId, Ids.New(),
            "succeeded", "x", 1, 0, 0, 0, 0, "", null, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, CancellationToken.None));
        var stillHeld = first is null ? 0 : await ScalarAsync(f.Connection,
            "SELECT count(*) FROM knowledge.connectors c JOIN knowledge.connector_runs r ON r.connector_id = c.id WHERE c.id = @id AND c.lease_id = @lease AND r.status = 'running'",
            ("id", first.ConnectorId), ("lease", first.Lease));
        var edited = first is null ? "no claim" : await CxEditedDuringRunAsync(f, first);
        foreach (var c in claims.Where(c => c != first))
            await CxWriteAsync(f, db => db.FinishConnectorRunAsync(c.WorkspaceId, c.ConnectorId, c.RunId, c.Lease, "failed", "", 0, 0, 0, 0, 0, "scenario", null,
                DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, CancellationToken.None));
        await ExecAsync(f.Connection, "UPDATE knowledge.connectors SET deleted_at = now() WHERE id = ANY(@ids)", ("ids", mine.ToArray()));
        return Expect(own.Count == 2 && own.Select(c => c.WorkspaceId).Distinct().Count() == 2, $"claimed {own.Count} of mine across {own.Select(c => c.WorkspaceId).Distinct().Count()} workspaces")
            ?? Expect(again is null, "a held connector (or the second one of a busy workspace) was claimed again")
            ?? Expect(wrong == 0 && stillHeld == 1, $"finishing with a wrong lease changed {wrong} rows")
            ?? (edited.Length == 0 ? null : edited);
    }

    private static async Task<string> CxEditedDuringRunAsync(RunsFixture f, ConnectorClaim claim)
    {
        var due = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
        await ExecAsync(f.Connection, "UPDATE knowledge.connectors SET cursor = '', next_run_at = @due, updated_at = now() + interval '1 minute' WHERE id = @id",
            ("due", due), ("id", claim.ConnectorId));
        var run = await CxWriteAsync(f, db => db.GetConnectorRunAsync(claim.WorkspaceId, claim.RunId, CancellationToken.None));
        var closed = await CxWriteAsync(f, db => db.FinishConnectorRunAsync(claim.WorkspaceId, claim.ConnectorId, claim.RunId, claim.Lease, "succeeded", "stale-sha",
            0, 0, 0, 0, 0, "", DateTimeOffset.UnixEpoch, run!.StartedAt, TimeProvider.System.GetUtcNow(), CancellationToken.None));
        var kept = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.connectors WHERE id = @id AND cursor = '' AND next_run_at = @due AND lease_id IS NULL",
            ("id", claim.ConnectorId), ("due", due));
        return closed == 1 && kept == 1 ? "" : $"a run overwrote the cursor or schedule of a connector edited meanwhile (closed {closed}, kept {kept})";
    }

    private static async Task<T> CxWriteAsync<T>(RunsFixture f, Func<Copilot.Data.IWriteSession, Task<T>> body)
    {
        await using var scope = f.Get<IServiceScopeFactory>().CreateAsyncScope();
        return await body(scope.ServiceProvider.GetRequiredService<Copilot.Data.IWriteSession>());
    }

    private static async Task<string?> CxDeletePurge(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "conn-delete");
        var a = await CxSaveAsync(f, f.Gina, ws, CxDraft("A", ConnectorKinds.Push, NoConfig));
        var b = await CxSaveAsync(f, f.Gina, ws, CxDraft("B", ConnectorKinds.Push, NoConfig));
        var pushed = new List<DocumentUpsert>();
        foreach (var (c, name) in new[] { (a.Id, "a1.md"), (a.Id, "a2.md"), (b.Id, "b1.md") })
            pushed.Add(await CxPushAsync(f, f.Gina, ws, c, name, "1", "Nội dung " + name));
        await f.As(f.Gina, m => m.Send(new DeleteConnectorCommand(ws, a.Id, false)).AsTask());
        await f.As(f.Gina, m => m.Send(new DeleteConnectorCommand(ws, b.Id, true)).AsTask());
        var purger = f.Get<ConnectorPurger>();
        for (var i = 0; i < 20 && await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.connectors WHERE id = @id AND purged_at IS NULL", ("id", a.Id)) > 0; i++)
            await purger.PurgeOnceAsync(CancellationToken.None);
        var purged = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.connectors WHERE id = @id AND purged_at IS NOT NULL", ("id", a.Id));
        var liveA = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.sources WHERE connector_id = @id AND deleted_at IS NULL", ("id", a.Id));
        var filesA = await ScalarAsync(f.Connection, """
            SELECT count(*) FROM files.files fl JOIN knowledge.sources s ON s.file_id = fl.id WHERE s.connector_id = @id AND fl.deleted_at IS NULL
            """, ("id", a.Id));
        var kept = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.sources WHERE id = @id AND deleted_at IS NULL AND connector_id IS NULL AND external_id = 'b1.md'",
            ("id", pushed[2].SourceId));
        var listed = await f.As(f.Gina, m => m.Query(new ListConnectorsQuery(ws)).AsTask());
        var detached = new ConnectorSourceRow(pushed[2].SourceId, "b1.md", "1", "", "queued", Guid.Empty, f.Gina);
        var mirrorDeleted = await f.Get<ConnectorDocuments>().DeleteAsync(ws, b.Id, detached, CancellationToken.None);
        var stillKept = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.sources WHERE id = @id AND deleted_at IS NULL", ("id", pushed[2].SourceId));
        return Expect(!mirrorDeleted && stillKept == 1, "a late mirror pass deleted a detached document")
            ?? Expect(purged == 1 && liveA == 0 && filesA == 0, $"purge: purged {purged}, live sources {liveA}, live files {filesA}")
            ?? Expect(kept == 1, "keep_sources did not keep the document as a plain source")
            ?? Expect(listed.Count == 0, "deleted connectors are still listed");
    }

    private static async Task<string?> CxQuota(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "conn-quota");
        await IngestAsync(f, ws, null, "co-san.txt", "Một tài liệu đã có trong kho.");
        await f.As(f.Gina, m => m.Send(new SetQuotaCommand(ws, 1, 0, false)).AsTask(), true);
        var push = await CxSaveAsync(f, f.Gina, ws, CxDraft("Đẩy", ConnectorKinds.Push, NoConfig));
        var blocked = await Throws<ResourceExhaustedException>(() => CxPushAsync(f, f.Gina, ws, push.Id, "moi.md", "1", "Tài liệu mới."));
        var sources = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.sources WHERE connector_id = @id", ("id", push.Id));
        return Expect(blocked?.Reason == "KNOWLEDGE_QUOTA" && sources == 0, $"push at the quota: {blocked?.Reason ?? "accepted"}, sources {sources}");
    }

    private static async Task<ConnectorRunRow> CxRunAsync(RunsFixture f, Guid ws, Guid connector)
    {
        await f.As(f.Gina, m => m.Send(new RunConnectorCommand(ws, connector)).AsTask());
        var runner = f.Get<ConnectorRunner>();
        for (var i = 0; i < 20; i++)
        {
            var claim = await runner.ClaimAsync(CancellationToken.None) ?? throw new InvalidOperationException("the requested connector was not claimed");
            var run = await runner.RunAsync(claim.WorkspaceId, claim.ConnectorId, claim.Lease, claim.RunId, CancellationToken.None);
            if (claim.ConnectorId == connector) return run;
        }
        throw new InvalidOperationException("the requested connector was never claimed");
    }

    private sealed class CxGitea
    {
        public string Sha { get; set; } = "";
        public byte[] Archive { get; set; } = [];

        public FakeResponse Reply(HttpListenerRequest r) =>
            r.RawUrl == "/api/v1/repos/acme/kb/branches/main"
                ? new FakeResponse(200, Encoding.UTF8.GetBytes($"{{\"name\":\"main\",\"commit\":{{\"id\":\"{Sha}\"}}}}"), "application/json")
                : r.RawUrl == $"/api/v1/repos/acme/kb/archive/{Sha}.tar.gz" ? new FakeResponse(200, Archive, "application/gzip") : new FakeResponse(404, []);

        public void Commit(string sha, params (string Path, string Text)[] files)
        {
            Sha = sha;
            Archive = FakeArchive.TarGz([.. files.Select(x => ("kb-" + sha[..6] + "/" + x.Path, Encoding.UTF8.GetBytes(x.Text)))]);
        }
    }

    private static async Task<string?> CxGitMirror(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "git-mirror");
        var git = new CxGitea();
        await using var server = new FakeHttpServer { Handler = git.Reply }.Start();
        var config = new Dictionary<string, string> { ["provider"] = "gitea", ["base_url"] = server.BaseUri.ToString().TrimEnd('/'), ["repo"] = "acme/kb" };
        var connector = await CxSaveAsync(f, f.Gina, ws, CxDraft("Sổ tay", ConnectorKinds.Git, config));
        try
        {
            git.Commit("1111111111111111111111111111111111111111", ("a.md", "Alpha một."), ("b.md", "Beta."));
            var first = await CxRunAsync(f, ws, connector.Id);
            var archives = server.Requests.Count(q => q.Contains("/archive/", StringComparison.Ordinal));
            var second = await CxRunAsync(f, ws, connector.Id);
            var archivesAfter = server.Requests.Count(q => q.Contains("/archive/", StringComparison.Ordinal));
            git.Commit("2222222222222222222222222222222222222222", ("a.md", "Alpha hai."), ("c.md", "Gamma."));
            var third = await CxRunAsync(f, ws, connector.Id);
            return Expect(first is { Status: "succeeded", Added: 2 } && first.Cursor == git.Sha.Replace('2', '1'), CxRun("first", first))
                ?? Expect(second is { Status: "succeeded", Added: 0, Updated: 0, Deleted: 0, Skipped: 0 } && archivesAfter == archives,
                    CxRun("same commit", second) + $" archives {archives}->{archivesAfter}")
                ?? Expect(third is { Status: "succeeded", Added: 1, Updated: 1, Deleted: 1 }, CxRun("new commit", third))
                ?? await CxGitKeepAndEmptyAsync(f, ws, connector, config, git);
        }
        finally
        {
            await f.As(f.Gina, m => m.Send(new DeleteConnectorCommand(ws, connector.Id, false)).AsTask());
        }
    }

    private static async Task<string?> CxGitKeepAndEmptyAsync(RunsFixture f, Guid ws, ConnectorView connector, Dictionary<string, string> config, CxGitea git)
    {
        await CxSaveAsync(f, f.Gina, ws, CxDraft("Sổ tay", ConnectorKinds.Git, config, id: connector.Id, keepDeleted: true));
        git.Commit("3333333333333333333333333333333333333333", ("a.md", "Alpha hai."));
        var kept = await CxRunAsync(f, ws, connector.Id);
        var cStill = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.sources WHERE connector_id = @id AND external_id = 'c.md' AND deleted_at IS NULL",
            ("id", connector.Id));
        await CxSaveAsync(f, f.Gina, ws, CxDraft("Sổ tay", ConnectorKinds.Git, config, id: connector.Id));
        git.Commit("4444444444444444444444444444444444444444", ("logo.png", "png"));
        var empty = await CxRunAsync(f, ws, connector.Id);
        var live = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.sources WHERE connector_id = @id AND deleted_at IS NULL", ("id", connector.Id));
        return Expect(kept is { Status: "succeeded", Deleted: 0 } && cStill == 1, CxRun("keep_deleted", kept) + $" c live {cStill}")
            ?? Expect(empty.Status == "partial" && empty.Error.StartsWith("KNOWLEDGE_CONNECTOR_EMPTY", StringComparison.Ordinal) && empty.Deleted == 0 && live == 2,
                CxRun("empty archive", empty) + $" live {live}");
    }

    private static string CxRun(string what, ConnectorRunRow r) =>
        $"{what}: {r.Status} +{r.Added} ~{r.Updated} -{r.Deleted} ={r.Skipped} !{r.Failed} {r.Error}";

    private static async Task<string?> CxRunNow(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "run-now");
        var git = new CxGitea();
        git.Commit("5555555555555555555555555555555555555555", ("x.md", "Tài liệu x."));
        await using var server = new FakeHttpServer { Handler = git.Reply }.Start();
        var config = new Dictionary<string, string> { ["provider"] = "gitea", ["base_url"] = server.BaseUri.ToString().TrimEnd('/'), ["repo"] = "acme/kb" };
        var connector = await CxSaveAsync(f, f.Gina, ws, CxDraft("Chạy tay", ConnectorKinds.Git, config, cron: "0 3 * * *"));
        var push = await CxSaveAsync(f, f.Gina, ws, CxDraft("Đẩy", ConnectorKinds.Push, NoConfig));
        try
        {
            await f.As(f.Gina, m => m.Send(new RunConnectorCommand(ws, connector.Id)).AsTask());
            var requested = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.connectors WHERE id = @id AND run_requested_at IS NOT NULL", ("id", connector.Id));
            var run = await CxRunAsync(f, ws, connector.Id);
            var history = await f.As(f.Gina, m => m.Query(new ListConnectorRunsQuery(ws, connector.Id)).AsTask());
            var after = (await f.As(f.Gina, m => m.Query(new ListConnectorsQuery(ws)).AsTask())).Single(c => c.Id == connector.Id);
            var pushRun = await Throws<InvalidArgumentException>(() => f.As(f.Gina, m => m.Send(new RunConnectorCommand(ws, push.Id)).AsTask()));
            return Expect(requested == 1, "RunConnector did not request a run")
                ?? Expect(history.FirstOrDefault() is { Trigger: "manual", Status: "succeeded", Added: 1 } h && h.Id == run.Id, CxRun("history", history.FirstOrDefault() ?? run))
                ?? Expect(after is { Running: false, NextRunAt: not null, LastRun.Trigger: "manual" } && after.NextRunAt > DateTimeOffset.UnixEpoch, "connector after the run")
                ?? Expect(pushRun?.Reason == "VALIDATION_FAILED", $"running a push connector: {pushRun?.Reason ?? "accepted"}");
        }
        finally
        {
            await f.As(f.Gina, m => m.Send(new DeleteConnectorCommand(ws, connector.Id, false)).AsTask());
        }
    }
}
