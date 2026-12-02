using System.Text;
using Copilot.Cqrs;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Commands;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Context.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Scenarios;

public static partial class KnowledgeScenarios
{
    private static IEnumerable<Scenario> ContextConnectorScenarios(RunsFixture f)
    {
        yield return new("knowledge_context_connector_push_folder", () => CcPushFolder(f));
        yield return new("knowledge_context_connector_target_rules", () => CcTargetRules(f));
        yield return new("knowledge_context_connector_git_mirror", () => CcGitMirror(f));
        yield return new("knowledge_context_connector_delete_purge_or_detach", () => CcDeletePurge(f));
    }

    private static async Task<Guid> CcPackAsync(RunsFixture f, string layer, Guid? ws, Guid? owner, string name)
    {
        var id = Guid.CreateVersion7();
        await ExecAsync(f.Connection, """
            INSERT INTO knowledge.context_packs (id, layer, workspace_id, owner_user_id, name, created_by, created_at, updated_at)
            VALUES (@id, @layer, @ws, @owner, @name, @by, now(), now())
            """, ("id", id), ("layer", layer), ("ws", (object?)ws ?? DBNull.Value), ("owner", (object?)owner ?? DBNull.Value),
            ("name", name + "-" + id.ToString("N")[..8]), ("by", f.Gina));
        return id;
    }

    private static async Task<Guid> CcManualItemAsync(RunsFixture f, Guid pack, string path)
    {
        var id = Guid.CreateVersion7();
        await ExecAsync(f.Connection, """
            INSERT INTO knowledge.context_items (id, pack_id, path, kind, title, summary, content, content_sha256, created_at, updated_at)
            VALUES (@id, @pack, @path, 'doc', 'Manual', 'Written by hand.', 'Written by hand.', 'manual', now(), now())
            """, ("id", id), ("pack", pack), ("path", path));
        return id;
    }

    private static ConnectorDraft CcDraft(string name, string kind, IReadOnlyDictionary<string, string> config, Guid? pack, string scope = "workspace",
        string target = ConnectorTargets.Context, Guid? id = null) =>
        new(id, name, kind, scope, config, "", "", "UTC", true, false, 0, target, pack);

    private static Task<long> CcLiveAsync(RunsFixture f, Guid connector) =>
        ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.context_items WHERE connector_id = @id AND deleted_at IS NULL", ("id", connector));

    private static async Task<string?> CcPushFolder(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "ctx-push");
        var pack = await CcPackAsync(f, "workspace", ws, null, "repo");
        var push = await CxSaveAsync(f, f.Gina, ws, CcDraft("Repo", ConnectorKinds.Push, NoConfig, pack));
        List<DocumentUpsert> added = [];
        foreach (var path in new[] { "skills/plan/SKILL.md", "agents/dev.md", "CLAUDE.md" })
            added.Add(await CxPushAsync(f, f.Gina, ws, push.Id, path, "1", "# " + path + "\n\nBody of " + path + "."));
        var again = await CxPushAsync(f, f.Gina, ws, push.Id, "agents/dev.md", "1", "# agents/dev.md\n\nBody of agents/dev.md.");
        var changed = await CxPushAsync(f, f.Gina, ws, push.Id, "agents/dev.md", "2", "# agents/dev.md\n\nA new body.");
        var image = await Throws<InvalidArgumentException>(() => CxPushAsync(f, f.Gina, ws, push.Id, "logo.png", "1", "png"));
        var deleted = await f.As(f.Gina, m => m.Send(new DeleteDocumentCommand(ws, push.Id, "CLAUDE.md")).AsTask());
        var listed = (await f.As(f.Gina, m => m.Query(new ListConnectorsQuery(ws)).AsTask())).Single(c => c.Id == push.Id);
        var owned = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.context_items WHERE id = @id AND pack_id = @pack AND connector_id = @c",
            ("id", added[0].SourceId), ("pack", pack), ("c", push.Id));
        var sources = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.sources WHERE workspace_id = @ws", ("ws", ws));
        return Expect(added.All(a => a.Result == "added"), "first push: " + string.Join(",", added.Select(a => a.Result)))
            ?? Expect(again.Result == "unchanged" && again.SourceId == added[1].SourceId, $"same version: {again.Result}")
            ?? Expect(changed.Result == "updated" && changed.SourceId == added[1].SourceId, $"new content: {changed.Result}")
            ?? Expect(image?.Reason == "KNOWLEDGE_UNSUPPORTED", $"an image went into a context pack: {image?.Reason ?? "accepted"}")
            ?? Expect(deleted && await CcLiveAsync(f, push.Id) == 2, "DeleteDocument left the item")
            ?? Expect(listed is { Target: "context", Documents: 2 } && listed.ContextPackId == pack, $"listed {listed.Target} {listed.Documents}")
            ?? Expect(owned == 1 && sources == 0, $"item owned {owned}, knowledge sources written {sources}");
    }

    private static async Task<string?> CcTargetRules(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "ctx-rules");
        var shared = await CcPackAsync(f, "shared", null, null, "house");
        var franks = await CcPackAsync(f, "personal", ws, f.Frank, "notes");
        var team = await CcPackAsync(f, "workspace", ws, null, "team");
        var other = await CcPackAsync(f, "workspace", ws, null, "other");
        var wrongLayer = await Throws<InvalidArgumentException>(() => CxSaveAsync(f, f.Gina, ws, CcDraft("W", ConnectorKinds.Push, NoConfig, shared)));
        var stranger = await Throws<NotFoundException>(() => CxSaveAsync(f, f.Gina, ws, CcDraft("P", ConnectorKinds.Push, NoConfig, franks, "private")));
        var noPack = await Throws<InvalidArgumentException>(() => CxSaveAsync(f, f.Gina, ws, CcDraft("N", ConnectorKinds.Push, NoConfig, null)));
        var stray = await Throws<InvalidArgumentException>(() => CxSaveAsync(f, f.Gina, ws, CcDraft("S", ConnectorKinds.Push, NoConfig, team, target: "sources")));
        var saved = await CxSaveAsync(f, f.Gina, ws, CcDraft("Team", ConnectorKinds.Push, NoConfig, team));
        var retarget = await Throws<InvalidArgumentException>(() => CxSaveAsync(f, f.Gina, ws,
            CcDraft("Team", ConnectorKinds.Push, NoConfig, null, target: "sources", id: saved.Id)));
        var repack = await Throws<InvalidArgumentException>(() => CxSaveAsync(f, f.Gina, ws, CcDraft("Team", ConnectorKinds.Push, NoConfig, other, id: saved.Id)));
        var renamed = await CxSaveAsync(f, f.Gina, ws, CcDraft("Team 2", ConnectorKinds.Push, NoConfig, null, target: "", id: saved.Id));
        var boundKey = await CcBoundAdminAsync(f, ws, CcDraft("Instance", ConnectorKinds.Push, NoConfig, shared, "instance"));
        var admin = await CxSaveAsync(f, f.Gina, ws, CcDraft("Instance", ConnectorKinds.Push, NoConfig, shared, "instance"), admin: true);
        var inUse = await CcDeletePackAsync(f, team);
        return Expect(wrongLayer?.Reason == "KNOWLEDGE_CONTEXT_TARGET", $"workspace connector into a shared pack: {wrongLayer?.Reason ?? "accepted"}")
            ?? Expect(stranger?.Reason == "KNOWLEDGE_CONTEXT_NOT_FOUND", $"private connector into another user's pack: {stranger?.Reason ?? "accepted"}")
            ?? Expect(noPack?.Reason == "VALIDATION_FAILED" && stray?.Reason == "VALIDATION_FAILED", $"target without pack {noPack?.Reason}, pack without target {stray?.Reason}")
            ?? Expect(retarget?.Reason == "VALIDATION_FAILED" && repack?.Reason == "VALIDATION_FAILED", $"changing target {retarget?.Reason}, pack {repack?.Reason}")
            ?? Expect(renamed is { Name: "Team 2", Target: "context" } && renamed.ContextPackId == team, $"edit kept {renamed.Target} {renamed.ContextPackId}")
            ?? Expect(boundKey == "IAM_PERMISSION_DENIED", $"instance connector into a shared pack with a workspace key: {boundKey}")
            ?? Expect(admin is { Scope: "instance", Target: "context" } && admin.ContextPackId == shared, "instance admin could not target the shared pack")
            ?? inUse;
    }

    private static async Task<string> CcBoundAdminAsync(RunsFixture f, Guid ws, ConnectorDraft draft)
    {
        await using var sc = f.Get<IServiceScopeFactory>().CreateAsyncScope();
        sc.ServiceProvider.GetRequiredService<CurrentUser>().SignIn(f.Gina, true, ws);
        try
        {
            await sc.ServiceProvider.GetRequiredService<IMediator>().Send(new SaveConnectorCommand(ws, draft));
            return "accepted";
        }
        catch (AppException e) { return e.Reason; }
    }

    private static async Task<string?> CcDeletePackAsync(RunsFixture f, Guid pack)
    {
        var inUse = await Throws<ConflictException>(() => f.As(f.Gina, m => m.Send(new DeleteContextPackCommand(pack)).AsTask()));
        return Expect(inUse?.Reason == "KNOWLEDGE_CONTEXT_PACK_IN_USE", $"deleting a pack a connector writes into: {inUse?.Reason ?? "accepted"}");
    }

    private static async Task<string?> CcGitMirror(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "ctx-git");
        var pack = await CcPackAsync(f, "workspace", ws, null, "kb");
        var manual = await CcManualItemAsync(f, pack, "manual.md");
        var git = new CxGitea();
        await using var server = new FakeHttpServer { Handler = git.Reply }.Start();
        var config = new Dictionary<string, string> { ["provider"] = "gitea", ["base_url"] = server.BaseUri.ToString().TrimEnd('/'), ["repo"] = "acme/kb" };
        var connector = await CxSaveAsync(f, f.Gina, ws, CcDraft("Repo", ConnectorKinds.Git, config, pack));
        try
        {
            git.Commit("6666666666666666666666666666666666666666", ("a.md", "# A\n\nAlpha."), ("b.md", "# B\n\nBeta."), ("logo.png", "png"), ("data.csv", "a,b"));
            var first = await CxRunAsync(f, ws, connector.Id);
            git.Commit("7777777777777777777777777777777777777777", ("a.md", "# A\n\nAlpha."), ("manual.md", "# Taken\n\nFrom git."));
            var second = await CxRunAsync(f, ws, connector.Id);
            var b = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.context_items WHERE pack_id = @p AND path = 'b.md' AND deleted_at IS NOT NULL",
                ("p", pack));
            var kept = await ScalarAsync(f.Connection, """
                SELECT count(*) FROM knowledge.context_items WHERE id = @id AND deleted_at IS NULL AND connector_id IS NULL AND content = 'Written by hand.'
                """, ("id", manual));
            return Expect(first is { Status: "succeeded", Added: 2, Skipped: 1, Failed: 0 }, CxRun("first", first))
                ?? Expect(second is { Status: "partial", Added: 0, Updated: 0, Deleted: 1, Failed: 1 } && second.Error.Contains("KNOWLEDGE_CONTEXT_PATH_TAKEN"),
                    CxRun("second", second))
                ?? Expect(b == 1 && kept == 1 && await CcLiveAsync(f, connector.Id) == 1, $"b deleted {b}, manual item kept {kept}");
        }
        finally
        {
            await f.As(f.Gina, m => m.Send(new DeleteConnectorCommand(ws, connector.Id, false)).AsTask());
        }
    }

    private static async Task<string?> CcDeletePurge(RunsFixture f)
    {
        var ws = await WorkspaceAsync(f, "ctx-delete");
        var pack = await CcPackAsync(f, "workspace", ws, null, "docs");
        var manual = await CcManualItemAsync(f, pack, "manual.md");
        var a = await CxSaveAsync(f, f.Gina, ws, CcDraft("A", ConnectorKinds.Push, NoConfig, pack));
        var b = await CxSaveAsync(f, f.Gina, ws, CcDraft("B", ConnectorKinds.Push, NoConfig, pack));
        foreach (var (c, name) in new[] { (a.Id, "a1.md"), (a.Id, "a2.md"), (b.Id, "b1.md") })
            await CxPushAsync(f, f.Gina, ws, c, name, "1", "# " + name + "\n\nContent of " + name + ".");
        await f.As(f.Gina, m => m.Send(new DeleteConnectorCommand(ws, a.Id, false)).AsTask());
        await f.As(f.Gina, m => m.Send(new DeleteConnectorCommand(ws, b.Id, true)).AsTask());
        var purger = f.Get<ConnectorPurger>();
        for (var i = 0; i < 20 && await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.connectors WHERE id = @id AND purged_at IS NULL", ("id", a.Id)) > 0; i++)
            await purger.PurgeOnceAsync(CancellationToken.None);
        var purged = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.connectors WHERE id = @id AND purged_at IS NOT NULL", ("id", a.Id));
        var gone = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.context_items WHERE connector_id = @id AND deleted_at IS NOT NULL", ("id", a.Id));
        var detached = await ScalarAsync(f.Connection,
            "SELECT count(*) FROM knowledge.context_items WHERE pack_id = @p AND path = 'b1.md' AND deleted_at IS NULL AND connector_id IS NULL", ("p", pack));
        var manualLive = await ScalarAsync(f.Connection, "SELECT count(*) FROM knowledge.context_items WHERE id = @id AND deleted_at IS NULL", ("id", manual));
        return Expect(purged == 1 && gone == 2 && await CcLiveAsync(f, a.Id) == 0, $"purge: purged {purged}, deleted items {gone}")
            ?? Expect(detached == 1, "keep_sources did not keep the item without its connector")
            ?? Expect(manualLive == 1, "deleting a connector removed an item written by hand");
    }
}
