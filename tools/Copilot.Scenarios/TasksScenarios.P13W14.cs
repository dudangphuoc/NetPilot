using System.Globalization;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Files.Commands;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Tasks.Attachments;
using Copilot.Modules.Tasks.Comments;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Journal;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tasks.Public;
using Copilot.Modules.Tasks.Sync;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksP13W14Scenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p13w14_attachment_rules", () => Attachments(f));
        yield return new("tasks_p13w14_attachment_file_access_and_public", () => FileAccess(f));
        yield return new("tasks_p13w14_comment_edit_delete", () => Comments(f));
        yield return new("tasks_p13w14_jira_comment_resync", () => JiraComments(f));
        yield return new("tasks_p13w14_sync_now_admin_only", () => SyncNow(f));
    }

    private static async Task<string?> Attachments(RunsFixture f)
    {
        var p = await CreateAsync(f, f.Frank, "Đính kèm");
        var other = await CreateAsync(f, f.Frank, "Dự án khác");
        try
        {
            await ProjectJoin.AddMemberAsync(f, f.Frank, f.Erin, p.Id, "erin@copilot.local", "read");
            var item = await ItemAsync(f, f.Frank, p, "Có đính kèm");
            var big = await UploadAsync(f, f.Frank, p.WorkspaceId, "big.bin", "application/octet-stream", 11 * 1024 * 1024);
            var foreign = await UploadAsync(f, f.Frank, other.WorkspaceId, "other.png", "image/png", 2048);
            var ok = await UploadAsync(f, f.Frank, p.WorkspaceId, "ok.png", "image/png", 2048);
            var tooLarge = await Throws<InvalidArgumentException>(() => AttachAsync(f, f.Frank, p, item, big));
            var wrongWs = await Throws<NotFoundException>(() => AttachAsync(f, f.Frank, p, item, foreign));
            var reader = await Throws<ForbiddenException>(() => AttachAsync(f, f.Erin, p, item, ok));
            var added = await AttachAsync(f, f.Frank, p, item, ok);
            var listed = await f.As(f.Erin, m => m.Query(new ListTaskAttachmentsQuery(p.WorkspaceId, item.Id)).AsTask());
            return Expect(tooLarge?.Reason == "TASKS_ATTACHMENT_TOO_LARGE", $"11 MB: {tooLarge?.Reason ?? "accepted"}")
                ?? Expect(wrongWs?.Reason == "TASKS_ATTACHMENT_FILE_NOT_FOUND", $"other workspace file: {wrongWs?.Reason ?? "accepted"}")
                ?? Expect(reader?.Reason == "TASKS_PROJECT_ROLE", $"read role: {reader?.Reason ?? "accepted"}")
                ?? Expect(listed.Count == 1 && listed[0].Row.Id == added.Row.Id && !listed[0].CanDelete, $"listed {listed.Count}");
        }
        finally
        {
            await DeleteAsync(f, p);
            await DeleteAsync(f, other);
        }
    }

    private static async Task<string?> FileAccess(RunsFixture f)
    {
        var p = await CreateAsync(f, f.Frank, "Tệp công khai");
        try
        {
            await ProjectJoin.AddMemberAsync(f, f.Frank, f.Erin, p.Id, "erin@copilot.local", "read");
            var item = await ItemAsync(f, f.Frank, p, "Ảnh");
            var file = await UploadAsync(f, f.Frank, p.WorkspaceId, "shot.png", "image/png", 4096);
            var loose = await UploadAsync(f, f.Frank, p.WorkspaceId, "loose.png", "image/png", 4096);
            await AttachAsync(f, f.Frank, p, item, file);
            var stranger = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Query(new GetTaskAttachmentFileQuery(file)).AsTask()));
            var member = await f.As(f.Erin, m => m.Query(new GetTaskAttachmentFileQuery(file)).AsTask());
            var slug = (await f.As(f.Frank, m => m.Send(new SetProjectPublishCommand(p.Id, true, false)).AsTask())).Slug;
            var published = await PublicAsync(f, slug, file);
            var notAttached = await PublicAsync(f, slug, loose);
            await f.As(f.Frank, m => m.Send(new SetProjectPublishCommand(p.Id, false, false)).AsTask());
            var unpublished = await PublicAsync(f, slug, file);
            return Expect(stranger is not null, "a non-member read the attachment")
                ?? Expect(member.Content.Length == 4096, $"member read {member.Content.Length} bytes")
                ?? Expect(published?.Content.Length == 4096, "published attachment not served")
                ?? Expect(notAttached is null, "a file that is not an attachment was served")
                ?? Expect(unpublished is null, "served after unpublishing");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> Comments(RunsFixture f)
    {
        var p = await CreateAsync(f, f.Frank, "Bình luận");
        try
        {
            await ProjectJoin.AddMemberAsync(f, f.Frank, f.Erin, p.Id, "erin@copilot.local", "write");
            var item = await ItemAsync(f, f.Frank, p, "Thảo luận");
            var erins = await f.As(f.Erin, m => m.Send(new AddTaskCommentCommand(p.WorkspaceId, item.Id, "Ý kiến của Erin")).AsTask());
            await f.As(f.Erin, m => m.Send(new UpdateTaskCommentCommand(p.WorkspaceId, erins, "Ý kiến đã sửa")).AsTask());
            var foreign = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new UpdateTaskCommentCommand(p.WorkspaceId, erins, "Sửa hộ")).AsTask()));
            var before = await ListAsync(f, f.Erin, p, item);
            await f.As(f.Frank, m => m.Send(new DeleteTaskCommentCommand(p.WorkspaceId, erins)).AsTask());
            var after = await ListAsync(f, f.Erin, p, item);
            var mine = before.Single(c => c.Row.Id == erins);
            var gone = after.Single(c => c.Row.Id == erins);
            return Expect(foreign?.Reason == "TASKS_COMMENT_NOT_AUTHOR", $"editing another's comment: {foreign?.Reason ?? "allowed"}")
                ?? Expect(mine.Row.Body == "Ý kiến đã sửa" && mine.Row.EditedAt is not null && mine.CanEdit && mine.CanDelete, "author edit not stored")
                ?? Expect(gone.Row.Deleted && gone.Row.Body == "" && !gone.CanEdit && !gone.CanDelete, "admin delete did not mark deleted");
        }
        finally { await DeleteAsync(f, p); }
    }

    private static async Task<string?> JiraComments(RunsFixture f)
    {
        await using var jira = new FakeJira().Start();
        var p = await CreateAsync(f, f.Gina, "Jira bình luận");
        try
        {
            jira.Add("CMT", "Việc có bình luận");
            jira.Comment("CMT-1", "acc-cara", "Bình luận đầu");
            jira.Comment("CMT-1", "acc-dan", "Bình luận hai");
            var fake = jira.Get("CMT-1").Comments;
            var (first, second) = (fake[0]["id"]!.GetValue<string>(), fake[1]["id"]!.GetValue<string>());
            var created = DateTimeOffset.Parse(fake[0]["created"]!.GetValue<string>(), CultureInfo.InvariantCulture);
            await ConnectAsync(f, jira, p);
            await SyncAsync(f, f.Gina, p);
            var once = await JiraListAsync(f, p);
            await SyncAsync(f, f.Gina, p);
            var twice = await JiraListAsync(f, p);
            jira.EditComment("CMT-1", first, "Bình luận đã sửa ở Jira");
            await SyncAsync(f, f.Gina, p);
            var edited = (await JiraListAsync(f, p)).Single(c => c.Row.ExternalId == first);
            jira.DeleteComment("CMT-1", second);
            await SyncAsync(f, f.Gina, p);
            var deleted = (await JiraListAsync(f, p)).Single(c => c.Row.ExternalId == second);
            var original = once.Single(c => c.Row.ExternalId == first);
            return Expect(once.Count == 2 && twice.Count == 2, $"comments after two syncs: {once.Count}, {twice.Count}")
                ?? Expect(original.Row.AuthorName == "Person acc-cara" && original.Row.At == created, $"author/time: {original.Row.AuthorName} {original.Row.At:o}")
                ?? Expect(original.Row.EditedAt is null && !original.CanEdit, "an untouched Jira comment looks edited or editable")
                ?? Expect(edited.Row.Body == "Bình luận đã sửa ở Jira" && edited.Row.EditedAt is not null, $"edited body: {edited.Row.Body}")
                ?? Expect(deleted.Row.Deleted, "a comment deleted in Jira is still live");
        }
        finally
        {
            await JiraConnect.CleanupAsync(f, p.Id, p.WorkspaceId);
            await DeleteAsync(f, p, f.Gina);
        }
    }

    private static async Task<string?> SyncNow(RunsFixture f)
    {
        await using var jira = new FakeJira().Start();
        var p = await CreateAsync(f, f.Gina, "Sync ngay");
        try
        {
            await ProjectJoin.AddMemberAsync(f, f.Gina, f.Erin, p.Id, "erin@copilot.local", "write");
            jira.Add("SYN", "Việc đồng bộ");
            await ConnectAsync(f, jira, p);
            var writer = await Throws<ForbiddenException>(() => f.As(f.Erin, m => m.Send(new RequestProjectSyncCommand(p.Id, "jira")).AsTask()));
            var first = await f.As(f.Gina, m => m.Send(new RequestProjectSyncCommand(p.Id, "jira")).AsTask());
            var second = await f.As(f.Gina, m => m.Send(new RequestProjectSyncCommand(p.Id, "jira")).AsTask());
            var queued = await StateAsync(f, p);
            await RunClaimedAsync(f, p);
            var done = await StateAsync(f, p);
            return Expect(writer?.Reason == "TASKS_PROJECT_ROLE", $"write role: {writer?.Reason ?? "allowed"}")
                ?? Expect(!first && second, $"already_running: first {first}, second {second}")
                ?? Expect(queued?.State == ProjectSyncStates.Queued, $"before the run: {queued?.State}")
                ?? Expect(done is { State: ProjectSyncStates.Succeeded, Count: 1 } && done.FinishedAt is not null, $"after the run: {done?.State} {done?.Count} {done?.Error}");
        }
        finally
        {
            await JiraConnect.CleanupAsync(f, p.Id, p.WorkspaceId);
            await DeleteAsync(f, p, f.Gina);
        }
    }

    private static async Task<ProjectSyncState?> StateAsync(RunsFixture f, ProjectDetailRow p) =>
        (await f.As(f.Gina, m => m.Query(new GetProjectSyncStateQuery(p.Id)).AsTask())).SingleOrDefault(s => s.Source == "jira");

    private static Task ConnectAsync(RunsFixture f, FakeJira jira, ProjectDetailRow p) =>
        JiraConnect.SaveAsync(f, f.Gina, new JiraConnectionSetup(p.Id, null, "Jira " + p.Key, jira.BaseUrl, jira.Email, jira.Token, "project = CMT",
            FakeJira.StoryPoints, "Task", "", "UTC", false));

    private static async Task SyncAsync(RunsFixture f, Guid admin, ProjectDetailRow p)
    {
        await f.As(admin, m => m.Send(new RequestProjectSyncCommand(p.Id, "jira")).AsTask());
        await RunClaimedAsync(f, p);
    }

    private static async Task RunClaimedAsync(RunsFixture f, ProjectDetailRow p)
    {
        var runner = f.Get<Copilot.Modules.Tasks.Jira.Sync.JiraRunner>();
        for (var i = 0; i < 20; i++)
        {
            var claim = await runner.ClaimAsync(CancellationToken.None) ?? throw new InvalidOperationException("no Jira run was claimed");
            await runner.RunAsync(claim, CancellationToken.None);
            if (claim.WorkspaceId == p.WorkspaceId) return;
        }
        throw new InvalidOperationException("the project's Jira run was never claimed");
    }

    private static async Task<List<TaskCommentView>> JiraListAsync(RunsFixture f, ProjectDetailRow p)
    {
        var items = await f.As(f.Gina, m => m.Query(new ListTaskItemsQuery(p.WorkspaceId, null, null, null, null, 200)).AsTask());
        return [.. (await ListAsync(f, f.Gina, p, items.Single())).Where(c => c.Row.Source == "jira")];
    }

    private static Task<List<TaskCommentView>> ListAsync(RunsFixture f, Guid user, ProjectDetailRow p, ItemRow item) =>
        f.As(user, m => m.Query(new ListTaskCommentsV2Query(p.WorkspaceId, item.Id, 200)).AsTask());

    private static Task<Copilot.Modules.Files.Persistence.FileContentRow?> PublicAsync(RunsFixture f, string slug, Guid file) =>
        f.InScope(f.Gina, sp => PublicFiles.FileAsync(sp.GetRequiredService<IReadSession>(), sp.GetRequiredService<FileStore>(), slug, file,
            CancellationToken.None));

    private static async Task<Guid> UploadAsync(RunsFixture f, Guid user, Guid workspace, string name, string mediaType, int size) =>
        (await f.As(user, m => m.Send(new UploadFileCommand(workspace, name, mediaType, new byte[size])).AsTask())).Id;

    private static Task<AttachmentView> AttachAsync(RunsFixture f, Guid user, ProjectDetailRow p, ItemRow item, Guid file) =>
        f.As(user, m => m.Send(new AddTaskAttachmentCommand(p.WorkspaceId, item.Id, file, false)).AsTask());

    private static Task<ProjectDetailRow> CreateAsync(RunsFixture f, Guid owner, string name) =>
        f.As(owner, m => m.Send(new CreateTaskProjectCommand(NewKey("W"), name, "P13W14", "blank_table")).AsTask());

    private static Task<ItemRow> ItemAsync(RunsFixture f, Guid user, ProjectDetailRow p, string title) =>
        f.As(user, m => m.Send(new CreateTaskItemCommand(p.WorkspaceId, title, "", p.Id, null, null, null, null, null, null, null, [])).AsTask());

    private static string NewKey(string prefix) => prefix + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant();

    private static async Task DeleteAsync(RunsFixture f, ProjectDetailRow p, Guid? owner = null)
    {
        await using (var conn = new NpgsqlConnection(f.Connection))
        {
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand("""
                DELETE FROM tasks.item_attachments WHERE workspace_id = @ws;
                DELETE FROM files.files WHERE workspace_id = @ws;
                DELETE FROM tasks.project_access_audit WHERE project_id = @id;
                DELETE FROM tasks.project_join_requests WHERE project_id = @id;
                DELETE FROM tasks.project_invites WHERE project_id = @id;
                """, conn);
            cmd.Parameters.AddWithValue("ws", p.WorkspaceId);
            cmd.Parameters.AddWithValue("id", p.Id);
            await cmd.ExecuteNonQueryAsync();
        }
        await f.As(owner ?? f.Frank, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
    }

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
