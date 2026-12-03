using Copilot.Data;
using Copilot.Harness.Testing;
using Copilot.Modules.Knowledge.Commands;
using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Modules.Tasks.History.KnowledgeFeed;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Journal;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Projects;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Scenarios;

public static class TasksP11W12Scenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_p11w12_readme_and_items_searchable_in_project_only", () => Searchable(f));
    }

    private static async Task<string?> Searchable(RunsFixture f)
    {
        var a = await CreateAsync(f, "Tri thức A");
        var b = await CreateAsync(f, "Tri thức B");
        var tag = Guid.CreateVersion7().ToString("N")[^8..];
        try
        {
            await f.As(f.Frank, m => m.Send(new UpdateTaskProjectCommand(a.Id, null, null, $"README cũ zephyr{tag}", null, null)).AsTask());
            var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(a.WorkspaceId, "Việc tri thức", $"Mô tả quasar{tag}", a.Id, null, null, null, null, null,
                null, null, [])).AsTask());
            await f.As(f.Frank, m => m.Send(new AddTaskCommentCommand(a.WorkspaceId, item.Id, $"Bình luận nebula{tag}")).AsTask());
            await FeedAsync(f);
            var first = await SearchAsync(f, a.WorkspaceId, $"zephyr{tag}");
            await f.As(f.Frank, m => m.Send(new UpdateTaskProjectCommand(a.Id, null, null, $"README mới pulsar{tag}", null, null)).AsTask());
            await FeedAsync(f);
            var edited = await SearchAsync(f, a.WorkspaceId, $"pulsar{tag}");
            var stale = await SearchAsync(f, a.WorkspaceId, $"zephyr{tag}");
            var described = await SearchAsync(f, a.WorkspaceId, $"quasar{tag}");
            var commented = await SearchAsync(f, a.WorkspaceId, $"nebula{tag}");
            var other = await SearchAsync(f, b.WorkspaceId, $"pulsar{tag}");
            var outsider = await Throws(() => f.As(f.Erin, m => m.Query(new SearchKnowledgeQuery(a.WorkspaceId, $"pulsar{tag}", 5)).AsTask()));
            return Expect(first, "README not searchable after feed")
                ?? Expect(edited, "edited README not searchable")
                ?? Expect(!stale, "old README text still searchable")
                ?? Expect(described && commented, $"item description {described}, comment {commented}")
                ?? Expect(!other, "another project found the README")
                ?? Expect(outsider, "a non-member searched the project knowledge");
        }
        finally
        {
            await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(a.Id)).AsTask());
            await f.As(f.Frank, m => m.Send(new DeleteTaskProjectCommand(b.Id)).AsTask());
        }
    }

    private static Task<ProjectDetailRow> CreateAsync(RunsFixture f, string name)
    {
        var key = "K" + Guid.CreateVersion7().ToString("N")[^8..].ToUpperInvariant();
        return f.As(f.Frank, m => m.Send(new CreateTaskProjectCommand(key, name, "", "blank_table")).AsTask());
    }

    private static async Task FeedAsync(RunsFixture f)
    {
        var steps = f.Get<ProjectKnowledgeSteps>();
        for (var round = 0; round < 20 && await steps.RunNextAsync(CancellationToken.None); round++) { }
        await ProcessQueuedAsync(f);
    }

    private static async Task ProcessQueuedAsync(RunsFixture f)
    {
        for (var i = 0; i < 500; i++)
        {
            ClaimedSource? claimed;
            await using (var scope = f.Get<IServiceScopeFactory>().CreateAsyncScope())
                claimed = await scope.ServiceProvider.GetRequiredService<IWriteSession>().ClaimSourceAsync(TimeProvider.System.GetUtcNow(), int.MaxValue,
                    CancellationToken.None);
            if (claimed is null) return;
            f.Model.Current = new ScriptedChatClient(ScriptedTurn.Say("{}"));
            var error = "";
            try { await f.Get<SourceProcessor>().RunAsync(claimed, CancellationToken.None); }
            catch (InvalidOperationException e) { error = e.Message; }
            await using (var scope = f.Get<IServiceScopeFactory>().CreateAsyncScope())
                await scope.ServiceProvider.GetRequiredService<IWriteSession>().FinishSourceAsync(claimed.Id, error.Length == 0 ? "ready" : "failed", error,
                    TimeProvider.System.GetUtcNow(), CancellationToken.None);
        }
    }

    private static async Task<bool> SearchAsync(RunsFixture f, Guid workspace, string word)
    {
        var result = await f.As(f.Frank, m => m.Query(new SearchKnowledgeQuery(workspace, word, 10)).AsTask());
        return result.Hits.Any(h => h.Text.Contains(word, StringComparison.Ordinal));
    }

    private static async Task<bool> Throws(Func<Task> body)
    {
        try { await body(); return false; }
        catch (Exception) { return true; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
