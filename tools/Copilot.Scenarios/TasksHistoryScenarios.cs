using System.Text.Json;
using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Harness.Testing;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.History.Releases;
using Copilot.Modules.Tasks.History.Timeline;
using Copilot.Modules.Tasks.Items;
using Copilot.Modules.Tasks.Policies;
using Microsoft.Extensions.AI;
using Npgsql;

namespace Copilot.Scenarios;

public static class TasksHistoryScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        yield return new("tasks_history_off_until_policy_then_records_tasks", () => Gate(f));
        yield return new("tasks_history_notes_decisions_search_and_edit_rules", () => Notes(f));
        yield return new("tasks_history_release_draft_publish_is_immutable", () => Releases(f));
        yield return new("tasks_history_tools_scoped_and_side_effects_marked", () => Tools(f));
        foreach (var scenario in TasksHistoryKnowledgeScenarios.All(f)) yield return scenario;
        foreach (var scenario in TasksW10ReleasesScenarios.All(f)) yield return scenario;
    }

    private static async Task<string?> Gate(RunsFixture f)
    {
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.Core, true, "")).AsTask());
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.History, false, "")).AsTask());
        var off = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Query(new ListTaskTimelineQuery(f.Workspace, null, null, null, null, 10)).AsTask()));
        var quiet = await NewTaskAsync(f, "Trước khi bật lịch sử");
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.History, true, "")).AsTask());
        var loud = await NewTaskAsync(f, "Sau khi bật lịch sử");
        await f.As(f.Frank, m => m.Send(new UpdateTaskItemCommand(f.Workspace, loud.Id, null, new TaskItemFields { Status = "In Progress" })).AsTask());
        var quietEntries = await f.As(f.Frank, m => m.Query(new ListTaskTimelineQuery(f.Workspace, null, quiet.Id, null, null, 10)).AsTask());
        var loudEntries = await f.As(f.Frank, m => m.Query(new ListTaskTimelineQuery(f.Workspace, null, loud.Id, "task", null, 10)).AsTask());
        var page = await f.As(f.Frank, m => m.Query(new ListTaskTimelineQuery(f.Workspace, null, loud.Id, null, loudEntries[0].Id, 10)).AsTask());
        return Expect(off?.Reason == "TASKS_FEATURE_DISABLED", $"history off: {off?.Reason ?? "allowed"}")
            ?? Expect(quietEntries.Count == 0, $"entries written while off: {quietEntries.Count}")
            ?? Expect(loudEntries.Select(e => e.Kind).SequenceEqual(["task.updated", "task.created"]) && loudEntries.All(e => !e.Editable),
                $"task entries: {string.Join(",", loudEntries.Select(e => e.Kind))}")
            ?? Expect(page.Count == 1 && page[0].Kind == "task.created", $"keyset page: {string.Join(",", page.Select(e => e.Kind))}");
    }

    private static async Task<string?> Notes(RunsFixture f)
    {
        await EnableAsync(f);
        var word = "quyết" + Guid.CreateVersion7().ToString("N")[..10];
        var decision = await f.As(f.Frank, m => m.Send(new AddTaskHistoryEntryCommand(f.Workspace, "Decision", $"Chọn Postgres làm hàng đợi {word}", null, null)).AsTask());
        var badKind = await Throws<ValidationException>(() => f.As(f.Frank, m => m.Send(new AddTaskHistoryEntryCommand(f.Workspace, "merge", "x", null, null)).AsTask()));
        var found = await f.As(f.Frank, m => m.Query(new SearchTaskHistoryQuery(f.Workspace, word, null, 5)).AsTask());
        var edited = await f.As(f.Frank, m => m.Send(new EditTaskHistoryEntryCommand(f.Workspace, decision.Id, $"Chọn Postgres (C-11) {word}", 1)).AsTask());
        var stale = await Throws<ConcurrencyConflictException>(() => f.As(f.Frank, m => m.Send(new EditTaskHistoryEntryCommand(f.Workspace, decision.Id, "cũ", 1)).AsTask()));
        var ginaNote = await f.As(f.Gina, m => m.Send(new AddTaskHistoryEntryCommand(f.Workspace, "note", "Ghi chú của Gina", null, null)).AsTask());
        var notAuthor = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new EditTaskHistoryEntryCommand(f.Workspace, ginaNote.Id, "sửa", null)).AsTask()));
        var byAdmin = await f.As(f.Erin, m => m.Send(new EditTaskHistoryEntryCommand(f.Workspace, decision.Id, $"Erin chốt {word}", null)).AsTask());
        var generated = (await f.As(f.Frank, m => m.Query(new ListTaskTimelineQuery(f.Workspace, null, null, "task", null, 1)).AsTask()))[0];
        var readOnly = await Throws<PreconditionException>(() => f.As(f.Gina, m => m.Send(new EditTaskHistoryEntryCommand(f.Workspace, generated.Id, "sửa", null)).AsTask()));
        var view = await f.As(f.Frank, m => m.Query(new GetTaskHistoryEntryQuery(f.Workspace, decision.Id)).AsTask());
        var outsider = await OutsiderAsync(f);
        var denied = await Throws<ForbiddenException>(() => f.As(outsider, m => m.Query(new SearchTaskHistoryQuery(f.Workspace, word, null, 5)).AsTask()));
        return Expect(decision is { Kind: "decision", Editable: true, Revision: 1 } && decision.AuthorUserId == f.Frank, $"decision: {decision.Kind} {decision.AuthorUserId}")
            ?? Expect(badKind is not null, "a generated kind was typed by hand")
            ?? Expect(found.Count == 1 && found[0].Id == decision.Id, $"search: {found.Count}")
            ?? Expect(edited.Revision == 2 && stale is not null, $"edit: r{edited.Revision}, stale {(stale is null ? "accepted" : "refused")}")
            ?? Expect(notAuthor?.Reason == "TASKS_HISTORY_NOT_AUTHOR", $"member edits another's note: {notAuthor?.Reason ?? "allowed"}")
            ?? Expect(byAdmin.Revision == 3, $"admin edit: r{byAdmin.Revision}")
            ?? Expect(readOnly?.Reason == "TASKS_HISTORY_ENTRY_READ_ONLY", $"generated entry edit: {readOnly?.Reason ?? "allowed"}")
            ?? Expect(view.Revisions.Select(r => r.Revision).SequenceEqual([2, 1]) && view.Revisions[^1].Body.StartsWith("Chọn Postgres làm", StringComparison.Ordinal),
                $"revisions: {string.Join(",", view.Revisions.Select(r => r.Revision))}")
            ?? Expect(denied?.Reason == "IAM_PERMISSION_DENIED", $"outsider search: {denied?.Reason ?? "allowed"}");
    }

    private static async Task<string?> Releases(RunsFixture f)
    {
        await EnableAsync(f);
        var item = await NewTaskAsync(f, "Phát hành bản đầu");
        await f.As(f.Frank, m => m.Send(new AddTaskHistoryEntryCommand(f.Workspace, "decision", "Phát hành hằng tuần", null, item.Id)).AsTask());
        var collected = await f.As(f.Frank, m => m.Query(new CollectTaskReleaseQuery(f.Workspace, null, null, null)).AsTask());
        f.Model.Current = new ScriptedChatClient(ScriptedTurn.Say("<think>x</think># Bản 0.1.0 — khởi đầu\n\n- ", item.Key, " Phát hành bản đầu"));
        var draft = await f.As(f.Frank, m => m.Send(new DraftTaskReleaseCommand(f.Workspace, null, "", "Cảm ơn cả nhóm", "", null, null)).AsTask());
        var memberPublish = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new PublishTaskReleaseCommand(f.Workspace, draft.Id)).AsTask()));
        var first = await f.As(f.Gina, m => m.Send(new PublishTaskReleaseCommand(f.Workspace, draft.Id)).AsTask());
        var again = await Throws<PreconditionException>(() => f.As(f.Gina, m => m.Send(new PublishTaskReleaseCommand(f.Workspace, draft.Id)).AsTask()));
        var frozen = await DirectUpdateRefusedAsync(f, draft.Id);
        var redraft = await f.As(f.Frank, m => m.Send(new SaveTaskReleaseDraftCommand(f.Workspace, null, "0.1.0", "", "# 0.1.0\n\nSửa lỗi chính tả", "", null, first.RangeTo)).AsTask());
        var second = await f.As(f.Gina, m => m.Send(new PublishTaskReleaseCommand(f.Workspace, redraft.Id)).AsTask());
        var versions = await f.As(f.Frank, m => m.Query(new ListTaskReleasesQuery(f.Workspace, null, "0.1.0", 10)).AsTask());
        var next = await f.As(f.Frank, m => m.Query(new CollectTaskReleaseQuery(f.Workspace, null, null, null)).AsTask());
        var timeline = await f.As(f.Frank, m => m.Query(new ListTaskTimelineQuery(f.Workspace, null, null, "release", null, 10)).AsTask());
        return Expect(collected.SuggestedVersion == "0.1.0" && collected.Tasks.Any(t => t.ItemId == item.Id) && collected.Decisions.Any(d => d.ItemId == item.Id)
                && collected.PullRequests.Count == 0, $"collect: {collected.SuggestedVersion} tasks={collected.Tasks.Count} decisions={collected.Decisions.Count}")
            ?? Expect(draft is { Status: "draft", Version: "0.1.0", Revision: 0, Title: "Bản 0.1.0 — khởi đầu", ManualNotes: "Cảm ơn cả nhóm" }
                && draft.Body.Contains(item.Key, StringComparison.Ordinal) && !draft.Body.Contains("<think>", StringComparison.Ordinal)
                && draft.ItemRefs.Contains(item.Key, StringComparison.Ordinal), $"draft: {draft.Status} {draft.Version} '{draft.Title}'")
            ?? Expect(memberPublish?.Reason == "IAM_PERMISSION_DENIED", $"member publish: {memberPublish?.Reason ?? "allowed"}")
            ?? Expect(first is { Status: "published", Revision: 1 } && first.PublishedBy == f.Gina, $"publish: {first.Status} r{first.Revision}")
            ?? Expect(again?.Reason == "TASKS_RELEASE_PUBLISHED" && frozen, $"republish {again?.Reason ?? "allowed"}, db update refused {frozen}")
            ?? Expect(redraft.Id != draft.Id && redraft.RangeFrom == first.RangeFrom && redraft.RangeTo == first.RangeTo && second is { Status: "published", Revision: 2 },
                $"revision: {second.Status} r{second.Revision} range {redraft.RangeFrom}..{redraft.RangeTo} vs {first.RangeFrom}..{first.RangeTo}")
            ?? Expect(versions.Count == 2 && versions.All(v => v.Status == "published") && versions.Any(v => v.Body.Contains("khởi đầu", StringComparison.Ordinal)),
                $"versions: {string.Join(",", versions.Select(v => $"{v.Status}:{v.Revision}"))}")
            ?? Expect(next.SuggestedVersion == "0.2.0" && next.PreviousVersion == "0.1.0" && next.From == second.RangeTo, $"next: {next.SuggestedVersion} from {next.From}")
            ?? Expect(timeline.Count(e => e.Kind == HistoryKinds.Release) >= 2, $"release entries: {timeline.Count}");
    }

    private static async Task<string?> Tools(RunsFixture f)
    {
        await EnableAsync(f);
        var tools = f.Get<IEnumerable<AITool>>().OfType<AIFunction>().ToDictionary(t => t.Name, StringComparer.Ordinal);
        var word = "ghichu" + Guid.CreateVersion7().ToString("N")[..10];
        var added = await Invoke(tools["history_note_add"], f.Workspace, f.Frank, ("kind", "note"), ("body", $"Ghi chú qua tool {word}"));
        var search = await Invoke(tools["history_search"], f.Workspace, f.Frank, ("query", word));
        var get = await Invoke(tools["history_get"], f.Workspace, f.Frank, ("id", added.GetProperty("id").GetString()));
        var outsider = await OutsiderAsync(f);
        var denied = await Throws<ForbiddenException>(() => Invoke(tools["history_search"], f.Workspace, outsider, ("query", word)));
        var noWorkspace = await Invoke(tools["history_search"], null, f.Frank, ("query", word));
        var marks = new[] { "history_note_add", "release_draft", "history_search", "history_get" }.Select(n => ToolMetadata.IsSideEffect(tools[n])).ToArray();
        return Expect(added.GetProperty("kind").GetString() == "note", $"note_add: {added}")
            ?? Expect(search.GetProperty("results").GetArrayLength() == 1, $"search: {search}")
            ?? Expect(get.GetProperty("body").GetString()!.Contains(word, StringComparison.Ordinal), $"get: {get}")
            ?? Expect(denied?.Reason == "IAM_PERMISSION_DENIED", $"outsider tool: {denied?.Reason ?? "allowed"}")
            ?? Expect(noWorkspace.TryGetProperty("error", out _), $"no workspace: {noWorkspace}")
            ?? Expect(marks.SequenceEqual([true, true, false, false]), $"side effects: {string.Join(",", marks)}");
    }

    private static async Task<JsonElement> Invoke(AIFunction tool, Guid? workspace, Guid user, params (string Key, object? Value)[] args)
    {
        var arguments = new AIFunctionArguments(args.ToDictionary(a => a.Key, a => a.Value))
        {
            Context = new Dictionary<object, object?> { [ProviderScope.Key] = new ProviderScope(workspace, user) },
        };
        return (JsonElement)(await tool.InvokeAsync(arguments, CancellationToken.None))!;
    }

    private static async Task EnableAsync(RunsFixture f)
    {
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.Core, true, "")).AsTask());
        await f.As(f.Gina, m => m.Send(new SetTaskPolicyCommand(f.Workspace, TaskFeatures.History, true, "")).AsTask());
    }

    private static Task<Copilot.Modules.Tasks.Persistence.ItemRow> NewTaskAsync(RunsFixture f, string title) =>
        f.As(f.Frank, m => m.Send(new CreateTaskItemCommand(f.Workspace, title, "", null, null, null, null, null, null, null, null, [])).AsTask());

    private static async Task<bool> DirectUpdateRefusedAsync(RunsFixture f, Guid releaseId)
    {
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("UPDATE tasks_history.releases SET body = 'tampered' WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("id", releaseId);
        try { await cmd.ExecuteNonQueryAsync(); return false; }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.CheckViolation) { return true; }
    }

    private static async Task<Guid> OutsiderAsync(RunsFixture f)
    {
        var outsider = Guid.CreateVersion7();
        await using var conn = new NpgsqlConnection(f.Connection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("INSERT INTO iam.users (id, email, name, is_instance_admin, created_at) VALUES (@id, @email, 'Olga', false, now())", conn);
        cmd.Parameters.AddWithValue("id", outsider);
        cmd.Parameters.AddWithValue("email", $"olga-{outsider:N}@copilot.local");
        await cmd.ExecuteNonQueryAsync();
        return outsider;
    }

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
