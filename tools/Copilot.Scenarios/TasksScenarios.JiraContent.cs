using System.Text;
using Copilot.Modules.Tasks.Attachments;
using Copilot.Modules.Tasks.Comments;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Jira.Global;
using Copilot.Modules.Tasks.Jira.Persistence;
using Copilot.Modules.Tasks.Jira.Sync;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using static Copilot.Scenarios.TasksJiraScenarios;

namespace Copilot.Scenarios;

public static class TasksJiraContentScenarios
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52, 1, 2, 3, 4];

    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_jira_import_brings_images_attachments_comments_once", () => ImportContent(f));
    }

    private static async Task<string?> ImportContent(RunsFixture f)
    {
        await using var jira = new FakeJira().Start();
        var p = await f.As(f.Gina, m => m.Send(new CreateTaskProjectCommand("JCT" + Guid.CreateVersion7().ToString("N")[^6..].ToUpperInvariant(), "Content", "")).AsTask());
        Guid? global = null;
        try
        {
            Seed(jira);
            global = await f.As(f.Gina, m => m.Send(new SaveGlobalJiraConnectionCommand(null, "Content " + p.Key, jira.BaseUrl, jira.Email, jira.Token, null)).AsTask(),
                instanceAdmin: true);
            await f.As(f.Gina, m => m.Send(new SetProjectJiraCommand(p.Id, global.Value, "PC", "", FakeJira.StoryPoints, "Task", "", "UTC", false,
                JiraSyncScopes.All)).AsTask());
            var first = await f.As(f.Gina, m => m.Send(new ImportProjectJiraCommand(p.Id, null)).AsTask());
            var items = await ItemsAsync(f, p.WorkspaceId, p.Id);
            var item = items.FirstOrDefault(i => i.Title == "Parent with content");
            var child = items.FirstOrDefault(i => i.Title == "Child");
            if (item is null || child is null) return $"import did not create both tasks: {first.Status} {first.Error} {items.Count}";
            var downloads = jira.Downloads.Count;
            var before = await SnapshotAsync(f, p.WorkspaceId, item.Id);
            await f.As(f.Gina, m => m.Send(new ImportProjectJiraCommand(p.Id, null)).AsTask());
            var pulled = await f.As(f.Gina, m => m.Send(new PullJiraIssuesCommand(null, p.Id, "PC-1")).AsTask());
            var after = await SnapshotAsync(f, p.WorkspaceId, item.Id);
            return await VerifyAsync(f, jira, p.WorkspaceId, item.Id, child.Id, first, downloads, before, after, pulled);
        }
        finally
        {
            await f.As(f.Gina, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
            await IntegrationsCleanup.JiraAsync(f.Connection, [p.WorkspaceId], global is { } g ? [g] : []);
        }
    }

    private static void Seed(FakeJira jira)
    {
        var parent = jira.Add("PC", "Parent with content", i =>
        {
            i.Description = FakeJira.Issue.AdfWithImage("See the screenshot", "shot.png");
            i.Labels = ["ui", "bug"];
            i.Priority = "High";
            i.Due = "2026-12-31";
            i.Points = 5m;
        });
        jira.Attach("PC-1", "shot.png", "image/png", Png);
        jira.Attach("PC-1", "notes.txt", "text/plain", Encoding.UTF8.GetBytes("release notes"));
        jira.Comment("PC-1", "acc-ann", "First comment");
        jira.Comment("PC-1", "acc-bob", "Second comment");
        jira.Add("PC", "Child", i => i.ParentId = parent.Id);
    }

    private static async Task<string?> VerifyAsync(RunsFixture f, FakeJira jira, Guid workspace, Guid item, Guid child, JiraSyncRunRow first, int downloads,
        (List<AttachmentView> Attachments, List<TaskCommentView> Comments) before, (List<AttachmentView> Attachments, List<TaskCommentView> Comments) after,
        JiraKeyPullResult? pulled)
    {
        var image = before.Attachments.FirstOrDefault(a => a.Row.Name == "shot.png")?.Row;
        var file = image is null ? null : await f.As(f.Gina, m => m.Query(new GetTaskAttachmentFileQuery(image.FileId)).AsTask());
        var fresh = await f.As(f.Gina, m => m.Query(new GetTaskItemQuery(workspace, item)).AsTask());
        var childParent = await f.Get<JiraTransactions>().ReadAsync(db => db.FieldItemParentAsync(workspace, child, CancellationToken.None));
        var names = string.Join(",", before.Comments.Select(c => $"{c.Row.AuthorName}@{c.Row.At:HH:mm}"));
        return Expect(first.Status == "succeeded", $"first import: {first.Status} {first.Error}")
            ?? Expect(before.Attachments.Count == 2, $"attachments after import: {before.Attachments.Count}")
            ?? Expect(image is { Inline: true, MediaType: "image/png" }, $"image attachment: {image}")
            ?? Expect(file is not null && file.Content.AsSpan().SequenceEqual(Png), "image bytes differ from Jira")
            ?? Expect(image is not null && fresh.Description.Contains($"![shot.png](/files/{image.FileId})", StringComparison.Ordinal),
                $"description image: {fresh.Description}")
            ?? Expect(before.Comments.Count == 2 && before.Comments.All(c => c.Row.Source == "jira" && c.Row.AuthorName is { Length: > 0 }),
                $"comments: {names}")
            ?? Expect(fresh.Labels.Order(StringComparer.Ordinal).SequenceEqual(["bug", "ui"]) && fresh.Priority == "High" && fresh.StoryPoints == 5m
                && fresh.DueAt?.ToString("yyyy-MM-dd") == "2026-12-31", $"fields: {string.Join(",", fresh.Labels)} {fresh.Priority} {fresh.StoryPoints} {fresh.DueAt}")
            ?? Expect(childParent == item, $"child parent: {childParent}")
            ?? Expect(pulled is { Failed: 0, Missing: 0 }, $"pull by key: {pulled}")
            ?? Expect(after.Attachments.Count == 2 && after.Comments.Count == 2, $"re-sync duplicated: {after.Attachments.Count} attachments, {after.Comments.Count} comments")
            ?? Expect(jira.Downloads.Count == downloads, $"re-sync downloaded again: {downloads} then {jira.Downloads.Count}");
    }

    private static async Task<(List<AttachmentView> Attachments, List<TaskCommentView> Comments)> SnapshotAsync(RunsFixture f, Guid workspace, Guid item) =>
        (await f.As(f.Gina, m => m.Query(new ListTaskAttachmentsQuery(workspace, item)).AsTask()),
            [.. (await f.As(f.Gina, m => m.Query(new ListTaskCommentsV2Query(workspace, item, 100)).AsTask())).Where(c => !c.Row.Deleted)]);

    private static Task<List<ItemRow>> ItemsAsync(RunsFixture f, Guid workspace, Guid project) =>
        f.As(f.Gina, m => m.Query(new ListTaskItemsQuery(workspace, project, null, null, null, 50)).AsTask());
}
