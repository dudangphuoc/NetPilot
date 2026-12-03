using Copilot.Cqrs;
using Copilot.Harness.Testing;
using Copilot.Modules.Tasks.History.Persistence;
using Copilot.Modules.Tasks.History.Releases;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;

namespace Copilot.Scenarios;

public static class TasksP11W9Scenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p11w9_three_documents_drafted", () => Drafted(f));
        yield return new("tasks_p11w9_publish_freezes_documents", () => Frozen(f));
    }

    private static async Task<string?> Drafted(RunsFixture f)
    {
        var p = await SeedAsync(f);
        try
        {
            var release = await DraftAllAsync(f, p);
            var docs = await f.As(f.Frank, m => m.Query(new ListTaskReleaseDocumentsQuery(p.WorkspaceId, release.Id)).AsTask());
            var edited = await f.As(f.Frank, m => m.Send(new SaveTaskReleaseDocumentCommand(p.WorkspaceId, release.Id, "user_guide", "# 1.0.0\n\n1. Mở trang")).AsTask());
            var after = await f.As(f.Frank, m => m.Query(new ListTaskReleaseDocumentsQuery(p.WorkspaceId, release.Id)).AsTask());
            var outsider = await Throws<Exception>(() => f.As(f.Erin, m => m.Query(new ListTaskReleaseDocumentsQuery(p.WorkspaceId, release.Id)).AsTask()));
            var badKind = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new SaveTaskReleaseDocumentCommand(p.WorkspaceId, release.Id, "x", "y")).AsTask()));
            return Expect(docs.Select(d => d.Kind).SequenceEqual(ReleaseDocumentKind.All), $"kinds {string.Join(",", docs.Select(d => d.Kind))}")
                ?? Expect(docs.All(d => d.DraftSource.Contains("\"tasks\":", StringComparison.Ordinal)), "draft_source")
                ?? Expect(release.Body.StartsWith("# 1.0.0 — thay đổi", StringComparison.Ordinal), $"body {release.Body}")
                ?? Expect(edited.Body.EndsWith("Mở trang", StringComparison.Ordinal) && after.Single(d => d.Kind == "user_guide").Body == edited.Body, "edit not saved")
                ?? Expect(outsider is NotFoundException or ForbiddenException, "outsider saw documents")
                ?? Expect(badKind is not null, "bad kind accepted");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> Frozen(RunsFixture f)
    {
        var p = await SeedAsync(f);
        try
        {
            var release = await DraftAllAsync(f, p);
            await f.As(f.Frank, m => m.Send(new SaveTaskReleaseDocumentCommand(p.WorkspaceId, release.Id, "changes", "# 1.0.0\n\n- Sửa tay")).AsTask());
            var published = await f.As(f.Frank, m => m.Send(new PublishTaskReleaseCommand(p.WorkspaceId, release.Id)).AsTask());
            var edit = await Throws<PreconditionException>(() =>
                f.As(f.Frank, m => m.Send(new SaveTaskReleaseDocumentCommand(p.WorkspaceId, release.Id, "cheat_sheet", "z")).AsTask()));
            var docs = await f.As(f.Frank, m => m.Query(new ListTaskReleaseDocumentsQuery(p.WorkspaceId, release.Id)).AsTask());
            return Expect(published.Status == "published" && published.Body == "# 1.0.0\n\n- Sửa tay", $"published {published.Status} {published.Body}")
                ?? Expect(edit is not null, "edit after publish accepted")
                ?? Expect(docs.Count == 3 && docs.Single(d => d.Kind == "cheat_sheet").Body.StartsWith("# 1.0.0 — ghi nhớ", StringComparison.Ordinal), "documents changed");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<ReleaseRow> DraftAllAsync(RunsFixture f, ProjectDetailRow p)
    {
        f.Model.Current = new ScriptedChatClient(ScriptedTurn.Say("# 1.0.0 — thay đổi\n\n- Tính năng"), ScriptedTurn.Say("# 1.0.0 — hướng dẫn\n\n1. Bước"),
            ScriptedTurn.Say("# 1.0.0 — ghi nhớ\n\n| Việc | Cách | Ghi chú |"));
        ReleaseRow? last = null;
        foreach (var kind in ReleaseDocumentKind.All)
            last = await f.As(f.Frank, m => m.Send(new DraftTaskReleaseCommand(p.WorkspaceId, p.Id, "1.0.0", "Ghi chú", "", null, null, kind)).AsTask());
        return last!;
    }

    private static async Task<ProjectDetailRow> SeedAsync(RunsFixture f)
    {
        var key = "R" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant();
        var p = await f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand(key, "Dự án release", "", "blank_table")).AsTask());
        await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(p.WorkspaceId, "Trang mới", "Mô tả", p.Id, null, null, null, null, null, null, null, [])).AsTask());
        return p;
    }

    private static async Task DeleteAsync(RunsFixture f, ProjectDetailRow p) =>
        await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
