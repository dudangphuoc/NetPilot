using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Harness.Testing;
using Copilot.Modules.Runs.Commands;
using Copilot.Modules.Runs.Threads;
using Microsoft.Extensions.AI;

namespace Copilot.Scenarios;

/// <summary>P1 1.6 chat channel: background turns, thread trees (edit / regenerate branches), reconnect with after_seq,
/// client tools, cancel, private threads.</summary>
public static partial class ChatScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        var s = new ChatState();
        yield return new("chat_turn_creates_thread_and_answer", () => FirstTurn(f, s));
        yield return new("chat_second_turn_sends_history", () => SecondTurn(f, s));
        yield return new("chat_edit_question_branches", () => EditBranch(f, s));
        yield return new("chat_regenerate_adds_sibling_answer", () => Regenerate(f, s));
        yield return new("chat_reconnect_after_seq", () => Reconnect(f, s));
        yield return new("chat_client_tool_roundtrip", () => ClientTool(f));
        yield return new("chat_cancel_running_turn", () => CancelRunning(f));
        yield return new("threads_private_and_managed", () => Manage(f, s));
        yield return new("chat_requires_sign_in", () => Anonymous(f));
        yield return new("files_object_store_driver", () => ObjectStore(f));
        yield return new("chat_attachments_are_private", () => Attachments(f));
        yield return new("chat_feedback_votes", () => Feedback(f));
        yield return new("events_deltas_merged_after_run", () => EventsMerged(f));
        yield return new("remote_run_events_pushed_by_notify", () => RemoteRunPushed(f));
        yield return new("chat_compaction_replaces_history", () => Compaction(f));
        yield return new("chat_insights_usage_and_tools", () => Insights(f));
        yield return new("chat_model_title_and_waiting_dot", () => TitleAndWaiting(f));
    }

    private sealed class ChatState
    {
        public Guid Thread { get; set; }
        public Guid FirstQuestion { get; set; }
        public string FirstRun { get; set; } = "";
    }

    private static StartChatCommand Turn(RunsFixture f, string text, Guid? thread = null, Guid? parent = null, string agent = "ops", IReadOnlyList<ClientToolSpec>? tools = null) =>
        new(f.Workspace, agent, thread, parent, text, tools ?? []);

    private static async Task<string?> FirstTurn(RunsFixture f, ChatState s)
    {
        var (turn, events) = await f.ChatAsync(f.Erin, Turn(f, "Hoá đơn tháng 11 của tôi bị tính sai tiền, kiểm tra giúp với ạ"), ScriptedTurn.Say("Tôi ", "sẽ kiểm tra."));
        (s.Thread, s.FirstQuestion, s.FirstRun) = (turn.ThreadId, turn.UserMessageId, turn.RunId);
        var detail = await f.As(f.Erin, m => m.Query(new GetThreadQuery(turn.ThreadId)).AsTask());
        var answer = detail.Messages.SingleOrDefault(m => m.Role == "assistant");
        return Expect(events.Count > 0 && events[^1] is RunFinished, $"stream ended with {events.LastOrDefault()?.GetType().Name}")
            ?? Expect(events.Select(e => e.Seq).SequenceEqual(Enumerable.Range(1, events.Count).Select(i => (long)i)), "stream must be gap-free from seq 1")
            ?? Expect(detail.Thread.Title.StartsWith("Hoá đơn tháng 11", StringComparison.Ordinal) && detail.Thread.Title.Length <= 60, $"title '{detail.Thread.Title}'")
            ?? Expect(answer is { Text: "Tôi sẽ kiểm tra." } && answer.ParentId == turn.UserMessageId && answer.RunId == turn.RunId, "assistant message");
    }

    private static async Task<string?> SecondTurn(RunsFixture f, ChatState s)
    {
        var (turn, _) = await f.ChatAsync(f.Erin, Turn(f, "Số hoá đơn là HD-11", s.Thread), ScriptedTurn.Say("Đã thấy HD-11."));
        var sent = ((ScriptedChatClient)f.Model.Current).Requests[0].Messages.Select(m => $"{m.Role}:{m.Text}").ToList();
        var detail = await f.As(f.Erin, m => m.Query(new GetThreadQuery(s.Thread)).AsTask());
        var question = detail.Messages.Single(m => m.Id == turn.UserMessageId);
        var session = await f.As(f.Gina, m => m.Query(new GetSessionQuery(turn.RunId)).AsTask());
        return Expect(session.ThreadId == s.Thread && session.Runs.Select(r => r.Id).SequenceEqual([s.FirstRun, turn.RunId]) && session.Messages.Count == 4,
                $"session of the second run: {session.Runs.Count} runs, {session.Messages.Count} messages")
            ?? Expect(sent.Count == 4 && sent[1].StartsWith("user:Hoá đơn", StringComparison.Ordinal) && sent[2] == "assistant:Tôi sẽ kiểm tra." && sent[3] == "user:Số hoá đơn là HD-11",
                "history sent to the model: " + string.Join(" | ", sent))
            ?? Expect(question.ParentId == detail.Messages.Single(m => m.RunId == s.FirstRun).Id, "second question must follow the first answer");
    }

    private static async Task<string?> EditBranch(RunsFixture f, ChatState s)
    {
        var (turn, _) = await f.ChatAsync(f.Erin, Turn(f, "Hoá đơn tháng 10 bị sai", s.Thread, Guid.Empty), ScriptedTurn.Say("Tháng 10 à?"));
        var sent = ((ScriptedChatClient)f.Model.Current).Requests[0].Messages;
        var detail = await f.As(f.Erin, m => m.Query(new GetThreadQuery(s.Thread)).AsTask());
        var roots = detail.Messages.Where(m => m.ParentId is null).ToList();
        var badParent = await Throws<NotFoundException>(() => f.As(f.Erin, m => m.Send(Turn(f, "x", s.Thread, Guid.NewGuid())).AsTask()));
        return Expect(roots.Count == 2 && roots.Any(r => r.Id == turn.UserMessageId), $"edited question must be a second root, roots: {roots.Count}")
            ?? Expect(sent.Count == 2 && sent[1].Text == "Hoá đơn tháng 10 bị sai", "the edited branch must not carry the old history")
            ?? Expect(badParent?.Reason == "THREAD_MESSAGE_NOT_FOUND", "foreign parent accepted");
    }

    private static async Task<string?> Regenerate(RunsFixture f, ChatState s)
    {
        f.Model.Current = new ScriptedChatClient(ScriptedTurn.Say("Câu trả lời khác."));
        var turn = await f.As(f.Erin, m => m.Send(new RegenerateCommand(s.Thread, s.FirstQuestion)).AsTask());
        await f.FollowAsync(turn.RunId, 0);
        var sent = ((ScriptedChatClient)f.Model.Current).Requests[0].Messages;
        var detail = await f.As(f.Erin, m => m.Query(new GetThreadQuery(s.Thread)).AsTask());
        var answers = detail.Messages.Where(m => m.ParentId == s.FirstQuestion && m.Role == "assistant").Select(m => m.Text).ToList();
        return Expect(answers.Count == 2 && answers.Contains("Câu trả lời khác.") && answers.Contains("Tôi sẽ kiểm tra."), "answers: " + string.Join(" / ", answers))
            ?? Expect(sent.Count == 2 && sent[1].Role == ChatRole.User && sent[1].Text.StartsWith("Hoá đơn tháng 11", StringComparison.Ordinal), "regenerate history");
    }

    private static async Task<string?> Reconnect(RunsFixture f, ChatState s)
    {
        var all = await f.FollowAsync(s.FirstRun, 0);
        var tail = await f.FollowAsync(s.FirstRun, 2);
        return Expect(tail.Count == all.Count - 2 && tail[0].Seq == 3 && tail[^1] is RunFinished, $"replay after 2: {tail.Count} of {all.Count}");
    }

    private static async Task<string?> ClientTool(RunsFixture f)
    {
        var spec = new ClientToolSpec("pick_date", "Ask the user for a date", """{"type":"object","properties":{}}""");
        var (turn, events) = await f.ChatAsync(f.Erin, Turn(f, "Đặt lịch giúp tôi", agent: "client", tools: [spec]),
            ScriptedTurn.Call("pick_date", "d1"), ScriptedTurn.Say("Đã đặt ngày 2026-12-01."));
        var wrong = await Throws<PreconditionException>(() => f.As(f.Erin, m => m.Send(new SubmitToolResultCommand(turn.RunId, "nope", "{}", false)).AsTask()));
        var stranger = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new SubmitToolResultCommand(turn.RunId, "d1", "{}", false)).AsTask()));
        await f.As(f.Erin, m => m.Send(new SubmitToolResultCommand(turn.RunId, "d1", """{"date":"2026-12-01"}""", false)).AsTask());
        var rest = await f.FollowAsync(turn.RunId, events[^1].Seq);
        var detail = await f.As(f.Erin, m => m.Query(new GetThreadQuery(turn.ThreadId)).AsTask());
        return Expect(events[^1] is RunSuspended { Reason: "awaiting_client" } && events.OfType<ClientToolRequested>().Any(), "run did not wait for the client tool")
            ?? Expect(wrong?.Reason == "RUN_NOT_AWAITING_CLIENT", "result for an unknown call accepted")
            ?? Expect(stranger is not null, "a viewer submitted another user's client tool result")
            ?? Expect(rest.Count > 0 && rest[^1] is RunFinished, $"after submit: {rest.LastOrDefault()?.GetType().Name}")
            ?? Expect(detail.Messages.Any(m => m.Text == "Đã đặt ngày 2026-12-01."), "answer after client tool not stored");
    }

    private static async Task<string?> CancelRunning(RunsFixture f)
    {
        f.Model.Current = new ScriptedChatClient(ScriptedTurn.Call("slow_wait", "w1"), ScriptedTurn.Say("không tới đây"));
        var turn = await f.As(f.Erin, m => m.Send(Turn(f, "chờ lâu")).AsTask());
        await Task.Delay(300);
        await f.As(f.Erin, m => m.Send(new CancelRunCommand(turn.RunId)).AsTask());
        var events = await f.FollowAsync(turn.RunId, 0);
        var run = await f.As(f.Erin, m => m.Query(new GetRunQuery(turn.RunId)).AsTask());
        return Expect(run.Run.Status == RunStatus.Cancelled, $"status {run.Run.Status}") ?? Expect(events[^1] is RunFailed { Code: "RUN_CANCELLED" }, "stream did not end with RUN_CANCELLED");
    }

    private static async Task<string?> Manage(RunsFixture f, ChatState s)
    {
        var stranger = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Query(new GetThreadQuery(s.Thread)).AsTask()));
        var hijack = await Throws<NotFoundException>(() => f.As(f.Gina, m => m.Send(Turn(f, "x", s.Thread)).AsTask()));
        await f.As(f.Erin, m => m.Send(new UpdateThreadCommand(s.Thread, "Hoá đơn sai", true, false)).AsTask());
        var listed = await f.As(f.Erin, m => m.Query(new ListThreadsQuery(f.Workspace)).AsTask());
        var search = await f.As(f.Erin, m => m.Query(new ListThreadsQuery(f.Workspace, "đơn sai")).AsTask());
        var othersList = await f.As(f.Gina, m => m.Query(new ListThreadsQuery(f.Workspace)).AsTask());
        await f.As(f.Erin, m => m.Send(new UpdateThreadCommand(s.Thread, null, null, true)).AsTask());
        var afterDelete = await f.As(f.Erin, m => m.Query(new ListThreadsQuery(f.Workspace)).AsTask());
        return Expect(stranger?.Reason == "THREAD_NOT_FOUND" && hijack is not null, "another user reached the thread")
            ?? Expect(listed[0].Id == s.Thread && listed[0].Pinned && listed[0].Title == "Hoá đơn sai", "pinned thread must come first, renamed")
            ?? Expect(search.Count == 1, $"search found {search.Count}") ?? Expect(othersList.All(t => t.Id != s.Thread), "thread listed for another user")
            ?? Expect(afterDelete.All(t => t.Id != s.Thread), "deleted thread still listed");
    }

    private static async Task<string?> Anonymous(RunsFixture f)
    {
        var e = await Throws<UnauthenticatedException>(() => f.Anonymous(m => m.Send(Turn(f, "xin chào")).AsTask()));
        return Expect(e is not null, "anonymous chat allowed");
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }
}
