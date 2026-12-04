using Copilot.Cqrs;
using Copilot.Modules.Tasks.Comments;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Journal;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Copilot.Modules.Tasks.Sync;

namespace Copilot.Scenarios;

public static class TasksP13W15Scenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p13w15_comment_edit_delete_pushed_to_jira", () => JiraCommentPush(f));
    }

    private static async Task<string?> JiraCommentPush(RunsFixture f)
    {
        await using var jira = new FakeJira().Start();
        var p = await f.As(f.Gina, m => m.Send(new CreateTaskProjectCommand(NewKey("W"), "Đẩy sửa bình luận", "P13W15", "blank_table")).AsTask());
        try
        {
            var item = await ImportAsync(f, jira, p);
            var before = jira.Get("CED-1").Comments.Count;
            var id = await f.As(f.Gina, m => m.Send(new AddTaskCommentCommand(p.WorkspaceId, item, "Bản đầu từ Copilot")).AsTask());
            await TasksJiraSyncScenarios.DrainAsync(f);
            var pushed = (await ListAsync(f, p, item)).Single(c => c.Row.Id == id).Row.ExternalId;
            var remoteId = pushed is { } ext && ext.StartsWith(CommentRules.JiraPrefix, StringComparison.Ordinal) ? ext[CommentRules.JiraPrefix.Length..] : null;
            var added = jira.Get("CED-1").Comments.Count;
            await f.As(f.Gina, m => m.Send(new UpdateTaskCommentCommand(p.WorkspaceId, id, "Bản đã sửa ở Copilot")).AsTask());
            await TasksJiraSyncScenarios.DrainAsync(f);
            var edited = jira.Get("CED-1").Comments.FirstOrDefault(c => c["id"]!.GetValue<string>() == remoteId) is { } r ? FakeJira.Text(r["body"]) : null;
            var readOnly = await EditJiraOwnedAsync(f, p, item);
            await f.As(f.Gina, m => m.Send(new DeleteTaskCommentCommand(p.WorkspaceId, id)).AsTask());
            await TasksJiraSyncScenarios.DrainAsync(f);
            var stillRemote = jira.Get("CED-1").Comments.Any(c => c["id"]!.GetValue<string>() == remoteId);
            var deleted = (await ListAsync(f, p, item)).Single(c => c.Row.Id == id).Row.Deleted;
            return Expect(remoteId is not null && added == before + 1, $"push of the new comment: external {pushed ?? "none"}, Jira {before} -> {added}")
                ?? Expect(edited?.Contains("Bản đã sửa ở Copilot", StringComparison.Ordinal) == true, $"Jira body after edit: {edited ?? "missing"}")
                ?? Expect(readOnly == "TASKS_COMMENT_READ_ONLY", $"editing a Jira comment: {readOnly ?? "allowed"}")
                ?? Expect(!stillRemote && deleted, $"after delete: still in Jira {stillRemote}, local deleted {deleted}");
        }
        finally
        {
            await JiraConnect.CleanupAsync(f, p.Id, p.WorkspaceId);
            await f.As(f.Gina, m => m.Send(new DeleteTaskProjectCommand(p.Id)).AsTask());
        }
    }

    private static async Task<Guid> ImportAsync(RunsFixture f, FakeJira jira, ProjectDetailRow p)
    {
        jira.Add("CED", "Việc có bình luận đẩy đi");
        jira.Comment("CED-1", "acc-cara", "Bình luận từ Jira");
        await JiraConnect.SaveAsync(f, f.Gina, new JiraConnectionSetup(p.Id, null, "Jira " + p.Key, jira.BaseUrl, jira.Email, jira.Token, "project = CED",
            FakeJira.StoryPoints, "Task", "", "UTC", false));
        await f.As(f.Gina, m => m.Send(new RequestProjectSyncCommand(p.Id, "jira")).AsTask());
        await RunClaimedAsync(f, p);
        return (await f.As(f.Gina, m => m.Query(new ListTaskItemsQuery(p.WorkspaceId, null, null, null, null, 200)).AsTask())).Single().Id;
    }

    private static async Task<string?> EditJiraOwnedAsync(RunsFixture f, ProjectDetailRow p, Guid item)
    {
        var jiraOwned = (await ListAsync(f, p, item)).Single(c => c.Row.Source == "jira").Row.Id;
        try
        {
            await f.As(f.Gina, m => m.Send(new UpdateTaskCommentCommand(p.WorkspaceId, jiraOwned, "Sửa hộ Jira")).AsTask());
            return null;
        }
        catch (AppException e) { return e.Reason; }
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

    private static Task<List<TaskCommentView>> ListAsync(RunsFixture f, ProjectDetailRow p, Guid itemId) =>
        f.As(f.Gina, m => m.Query(new ListTaskCommentsV2Query(p.WorkspaceId, itemId, 200)).AsTask());

    private static string NewKey(string prefix) => prefix + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant();

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
