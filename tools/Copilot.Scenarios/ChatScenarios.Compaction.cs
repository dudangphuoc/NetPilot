using Copilot.Cqrs;
using Copilot.Harness.Testing;
using Copilot.Modules.Runs.Threads;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Copilot.Scenarios;

/// <summary>C-32: compaction (manual, one open per thread, summary replaces the old messages, auto when the window
/// fills) and per-turn insights (usage, request split, tool calls kept after the answer, private).</summary>
public static partial class ChatScenarios
{
    private static async Task<string?> Compaction(RunsFixture f)
    {
        var (first, _) = await f.ChatAsync(f.Erin, Turn(f, "Tôi tên Lan, cần báo giá 3 máy chủ"), ScriptedTurn.Say("Đã ghi nhận."));
        var thread = first.ThreadId;
        await f.ChatAsync(f.Erin, Turn(f, "Ngân sách 200 triệu", thread), ScriptedTurn.Say("Được."));
        await f.As(f.Erin, m => m.Send(new CompactThreadCommand(thread, null, "giữ con số")).AsTask());
        var twice = await Throws<ConflictException>(() => f.As(f.Erin, m => m.Send(new CompactThreadCommand(thread, null, "")).AsTask()));
        var stranger = await Throws<NotFoundException>(() => f.As(f.Frank, m => m.Send(new CompactThreadCommand(thread, null, "")).AsTask()));
        f.Model.Current = new ScriptedChatClient(ScriptedTurn.Say("<think></think>## Tóm tắt\n- Lan cần báo giá 3 máy chủ, ngân sách 200 triệu"));
        var ran = await f.Get<CompactionWorker>().RunOnceAsync(CancellationToken.None);
        var prompt = ((ScriptedChatClient)f.Model.Current).Requests[0].Messages[0].Text;
        var (_, _) = await f.ChatAsync(f.Erin, Turn(f, "Gửi báo giá đi", thread), ScriptedTurn.Say("Đây."));
        var sent = ((ScriptedChatClient)f.Model.Current).Requests[0].Messages;
        var insights = await f.As(f.Erin, m => m.Query(new GetThreadInsightsQuery(thread)).AsTask());
        var done = insights.Compactions.SingleOrDefault();
        var last = insights.Runs[^1].Stats;
        return Expect(twice?.Reason == "COMPACTION_RUNNING", "a second open compaction was accepted")
            ?? Expect(stranger?.Reason == "THREAD_NOT_FOUND", "another user compacted the thread")
            ?? Expect(ran && prompt.Contains("Ngân sách 200 triệu", StringComparison.Ordinal) && prompt.Contains("giữ con số", StringComparison.Ordinal), "summary prompt")
            ?? Expect(done is { Status: "done", Messages: 4, Trigger: "manual" } && done.Summary.StartsWith("## Tóm tắt", StringComparison.Ordinal),
                $"compaction {done?.Status} {done?.Messages} '{done?.Summary}' {done?.Error}")
            ?? Expect(sent.Count == 3 && sent[1].Role == ChatRole.System && sent[1].Text.StartsWith(ThreadTree.SummaryHeader, StringComparison.Ordinal)
                    && sent[1].Text.Contains("200 triệu", StringComparison.Ordinal) && sent[2].Text == "Gửi báo giá đi",
                "history after compaction: " + string.Join(" | ", sent.Select(m => $"{m.Role}:{m.Text[..Math.Min(30, m.Text.Length)]}")))
            ?? Expect(last.SummaryChars > 0 && last.SystemChars > 0 && last.MessageChars == "Gửi báo giá đi".Length, $"request split {last.SystemChars}/{last.SummaryChars}/{last.MessageChars}");
    }

    private static async Task<string?> TitleAndWaiting(RunsFixture f)
    {
        var (turn, _) = await f.ChatAsync(f.Erin, Turn(f, "cho mình hỏi về báo giá ba máy chủ cho văn phòng mới nhé"), ScriptedTurn.Say("Được."));
        var old = (await f.As(f.Erin, m => m.Query(new GetThreadQuery(turn.ThreadId)).AsTask())).Thread.Title;
        var scope = new Copilot.Harness.ProviderScope(f.Workspace, f.Erin);
        var titler = new ThreadTitler(new ScriptedChatClient(ScriptedTurn.Say("<think></think>\"Báo giá máy chủ.\"")), f.Get<IServiceScopeFactory>(),
            NullLogger<ThreadTitler>.Instance, "");
        await titler.TitleAsync(turn.ThreadId, old, "q", "a", scope, CancellationToken.None);
        var titled = (await f.As(f.Erin, m => m.Query(new GetThreadQuery(turn.ThreadId)).AsTask())).Thread.Title;
        var again = new ThreadTitler(new ScriptedChatClient(ScriptedTurn.Say("Khác")), f.Get<IServiceScopeFactory>(), NullLogger<ThreadTitler>.Instance, "");
        await again.TitleAsync(turn.ThreadId, old, "q", "a", scope, CancellationToken.None);
        var kept = (await f.As(f.Erin, m => m.Query(new GetThreadQuery(turn.ThreadId)).AsTask())).Thread.Title;
        var spec = new Copilot.Harness.ClientToolSpec("pick_date", "Ask the user for a date", """{"type":"object","properties":{}}""");
        var (waiting, _) = await f.ChatAsync(f.Erin, Turn(f, "Đặt lịch", agent: "client", tools: [spec]), ScriptedTurn.Call("pick_date", "d9"));
        var list = await f.As(f.Erin, m => m.Query(new ListThreadsQuery(f.Workspace, null, 50)).AsTask());
        await f.ChatAsync(f.Erin, Turn(f, "trả lời bằng model khác", turn.ThreadId) with { Model = "deepseek-pro" }, ScriptedTurn.Say("ok"));
        var picked = Copilot.Harness.ProviderScope.From(((ScriptedChatClient)f.Model.Current).Requests[0].Options).Model;
        var runs = await f.As(f.Erin, m => m.Query(new Copilot.Modules.Runs.Commands.ListRunsQuery(f.Workspace, null, 200)).AsTask());
        var listed = runs.Single(x => x.Id == turn.RunId);
        var outside = await f.RunAsync(f.Workspace, f.Erin, ScriptedTurn.Say("x"));
        var plain = runs.Count > 0 ? (await f.As(f.Erin, m => m.Query(new Copilot.Modules.Runs.Commands.ListRunsQuery(f.Workspace, null, 200)).AsTask()))
            .Single(x => x.Id == outside.OfType<Copilot.Harness.RunStarted>().Single().RunId) : null;
        return Expect(titled == "Báo giá máy chủ", $"title '{titled}'")
            ?? Expect(kept == "Báo giá máy chủ", $"a second title must not replace the first: '{kept}'")
            ?? Expect(list.Single(t => t.Id == waiting.ThreadId).Waiting && !list.Single(t => t.Id == turn.ThreadId).Waiting, "waiting dot")
            ?? Expect(picked == "deepseek-pro", $"picked model must reach the provider scope, got '{picked}'")
            ?? Expect(listed is { Title: "Báo giá máy chủ", Environment: "prod" } && listed.Question.StartsWith("cho mình hỏi", StringComparison.Ordinal),
                $"run list: '{listed.Title}' / '{listed.Question}' / {listed.Environment}")
            ?? Expect(plain is { Title: "", Question: "xử lý giúp" }, $"run outside a thread: question from the checkpoint, got '{plain?.Question}'");
    }

    private static async Task<string?> Insights(RunsFixture f)
    {
        var (turn, _) = await f.ChatAsync(f.Erin, Turn(f, "Thời tiết Huế?"),
            ScriptedTurn.Call("weather_get", "w1", new Dictionary<string, object?> { ["city"] = "Huế" }), ScriptedTurn.Say("Nắng, 31 độ.") with { InputTokens = 30_000, CostMicros = 1_200 });
        var insights = await f.As(f.Erin, m => m.Query(new GetThreadInsightsQuery(turn.ThreadId)).AsTask());
        var run = insights.Runs.Single();
        var tool = run.Tools.SingleOrDefault();
        var auto = insights.Compactions.SingleOrDefault();
        var stranger = await Throws<NotFoundException>(() => f.As(f.Frank, m => m.Query(new GetThreadInsightsQuery(turn.ThreadId)).AsTask()));
        var windows = new ContextWindows(new ConfigurationBuilder().AddInMemoryCollection([
            new("Chat:ContextWindows:qwen3", "16384"), new("Chat:ContextWindows:qwen3:8b-big", "40960"), new("Chat:AutoCompactPercent", "75")]).Build());
        return Expect(run.Stats is { Calls: 2, ToolCalls: 1, LastInputTokens: 30_000, InputTokens: 30_010, OutputTokens: 10, CostMicros: 1_200 }, $"usage {run.Stats}")
            ?? Expect(run.Stats.ToolChars > 0 && run.Stats.MessageChars > 0 && run.ContextWindow == insights.DefaultContextWindow, $"split/window {run.Stats.ToolChars} {run.ContextWindow}")
            ?? Expect(tool is { Tool: "weather_get", Done: true, IsError: false } && tool.Args.Contains("Huế", StringComparison.Ordinal) && tool.Result.Contains("31", StringComparison.Ordinal),
                $"tool kept: {tool}")
            ?? Expect(auto is { Trigger: "auto", Status: "pending" }, $"30k of 32k tokens must queue an auto compaction, got {auto?.Trigger}/{auto?.Status}")
            ?? Expect(stranger?.Reason == "THREAD_NOT_FOUND", "another user read the insights")
            ?? Expect(windows.For("qwen3:8b") == 16384 && windows.For("qwen3:8b-big-x") == 40960 && windows.For("other") == 32768
                    && windows.ShouldCompact("qwen3:8b", 12_288) && !windows.ShouldCompact("qwen3:8b", 12_287), "context windows / threshold");
    }
}
