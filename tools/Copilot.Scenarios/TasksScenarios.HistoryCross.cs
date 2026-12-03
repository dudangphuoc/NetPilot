using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Releases;
using Copilot.Modules.Tasks.History.Timeline;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Policies;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Scenarios;

public static class TasksHistoryCrossScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f, Func<Guid, Task<(string Repo, int Number)>> mergeOnFakeGitHub)
    {
        yield return new("tasks_history_cross_merge_reaches_timeline_and_release", () => MergeFlow(f, mergeOnFakeGitHub));
    }

    private static async Task<string?> MergeFlow(RunsFixture f, Func<Guid, Task<(string Repo, int Number)>> mergeOnFakeGitHub)
    {
        foreach (var feature in new[] { TaskFeatures.Core, TaskFeatures.History, TaskFeatures.GitHub })
            await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, feature, true, "")).AsTask());
        var source = await f.InScope(f.Gina, sp => Task.FromResult(sp.GetRequiredService<ITaskPrSource>().GetType().Name));
        if (source == nameof(EmptyTaskPrSource)) return "ITaskPrSource is still the empty core default: register the tasks-github module first";
        var item = await f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(f.Workspace, "Gắn PR và merge", "", null, null, null, null, null, null, null, null, []))
            .AsTask());
        var (repo, number) = await mergeOnFakeGitHub(item.Id);
        var entries = await f.As(f.Frank, m => m.Query(new ListTaskTimelineQuery(f.Workspace, null, item.Id, null, null, 50)).AsTask());
        var kinds = entries.Select(e => e.Kind.Split('.')[0]).ToHashSet(StringComparer.Ordinal);
        var collected = await f.As(f.Frank, m => m.Query(new CollectTaskReleaseQuery(f.Workspace, null, null, null)).AsTask());
        return Expect(kinds.Contains("pr") && kinds.Contains("merge"), $"timeline kinds: {string.Join(",", entries.Select(e => e.Kind))}")
            ?? Expect(entries.All(e => !e.Editable || HistoryKinds.IsManual(e.Kind)), "generated entry marked editable")
            ?? Expect(collected.PullRequests.Any(p => p.Repo == repo && p.Number == number && p.MergedAt is not null),
                $"release collection misses {repo}#{number}: {string.Join(",", collected.PullRequests.Select(p => $"{p.Repo}#{p.Number}"))}");
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
