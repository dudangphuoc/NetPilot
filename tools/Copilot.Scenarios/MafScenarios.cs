using Copilot.Harness;
using Copilot.Harness.Testing;
using Copilot.Modules.Governance.Commands;
using Copilot.Modules.Runs.Commands;
using Copilot.Modules.Runs.Persistence;
using Copilot.Modules.Runs.Threads;

namespace Copilot.Scenarios;

/// <summary>P1 1.7 MAF adapter: a Microsoft Agent Framework agent (ChatClientAgent) runs through Copilot's run model —
/// events, BYOK scope, governance (deny, approval with edited args, reject), kill switch, threads.</summary>
public static class MafScenarios
{
    public static IEnumerable<Scenario> All(RunsFixture f)
    {
        foreach (var (agent, prefix) in new[] { ("maf-ops", "maf"), ("maf-remote", "maf_runner") })
        {
            yield return new($"{prefix}_agent_text_tool_and_scope", () => TextAndTool(f, agent));
            yield return new($"{prefix}_approval_edit_and_resume", () => Approve(f, agent));
            yield return new($"{prefix}_rejection_reaches_model", () => Reject(f, agent));
            yield return new($"{prefix}_policy_deny_once", () => Deny(f, agent));
            yield return new($"{prefix}_kill_switch", () => Kill(f, agent));
            yield return new($"{prefix}_chat_turn_in_thread", () => Chat(f, agent));
        }
    }

    private static Dictionary<string, object?> Args(params (string K, object? V)[] kv) => kv.ToDictionary(x => x.K, x => x.V);

    private static async Task<string?> TextAndTool(RunsFixture f, string agent)
    {
        var events = await f.RunAgentAsync(agent, f.Workspace, f.Erin, ScriptedTurn.Call("weather_get", "m1", Args(("city", "Vinh"))), ScriptedTurn.Say("Vinh ", "đang nắng."));
        var model = (ScriptedChatClient)f.Model.Current;
        var scope = ProviderScope.From(model.Requests[0].Options);
        var result = events.OfType<ToolCallCompleted>().SingleOrDefault();
        var detail = await f.As(f.Erin, m => m.Query(new GetRunQuery(events[0].RunId)).AsTask());
        return Expect(events.OfType<ToolCallStarted>().Any(e => e.Tool == "weather_get") && result is { IsError: false } && result.ResultJson.Contains("Vinh", StringComparison.Ordinal),
                "tool call not mapped: " + string.Join(",", events.Select(e => e.GetType().Name)))
            ?? Expect(string.Concat(events.OfType<TextDelta>().Select(t => t.Delta)) == "Vinh đang nắng.", "text: " + string.Concat(events.OfType<TextDelta>().Select(t => t.Delta)) + " | " + string.Join(";", events.OfType<RunFailed>().Select(x => x.Code + ":" + x.Message)))
            ?? Expect(events[^1] is RunFinished && detail.Run.Status == RunStatus.Completed && detail.Run.AgentVersion == 1, $"run {detail.Run.Status}")
            ?? Expect(scope.WorkspaceId == f.Workspace && scope.UserId == f.Erin, "BYOK scope not applied to the MAF agent's model calls")
            ?? Expect(model.Requests[0].Options?.Instructions == "Bạn là trợ lý MAF." || model.Requests[0].Messages[0].Text == "Bạn là trợ lý MAF.", "MAF instructions not used")
            ?? Expect(events.Select(e => e.Seq).SequenceEqual(Enumerable.Range(1, events.Count).Select(i => (long)i)), "seq gaps");
    }

    private static async Task<string?> Approve(RunsFixture f, string agent)
    {
        var events = await f.RunAgentAsync(agent, f.Workspace, f.Erin, ScriptedTurn.Call("ticket_close", "m2", Args(("id", "T-9"), ("note", "gốc"))), ScriptedTurn.Say("Đã đóng T-9."));
        var runId = events[0].RunId;
        var approval = (await f.As(f.Erin, m => m.Query(new GetRunQuery(runId)).AsTask())).Approvals.SingleOrDefault();
        if (events[^1] is not RunSuspended || approval is null)
            return "MAF side-effect call did not suspend for approval: " + string.Join(",", events.Select(e => e.GetType().Name)) + " approvals="
                + (await f.As(f.Erin, m => m.Query(new GetRunQuery(runId)).AsTask())).Approvals.Count + " run=" + runId + " ev0=" + events[0].RunId;
        await f.As(f.Erin, m => m.Send(new DecideApprovalCommand(approval.Id, true, """{"id":"T-9","note":"sửa MAF"}""")).AsTask());
        await f.WaitAsync(runId);
        var detail = await f.As(f.Erin, m => m.Query(new GetRunQuery(runId)).AsTask());
        var result = detail.Events.LastOrDefault(e => e.Type == nameof(ToolCallCompleted))?.Payload ?? "";
        var model = (ScriptedChatClient)f.Model.Current;
        return Expect(detail.Run.Status == RunStatus.Completed, $"after approval: {detail.Run.Status}")
            ?? Expect(result.Contains("sửa MAF", StringComparison.Ordinal), $"edited arguments not used: {result}")
            ?? Expect(model.Requests.Count == 2 && model.Requests[1].Messages.Any(m => m.Contents.OfType<Microsoft.Extensions.AI.FunctionResultContent>().Any()),
                "the restored MAF session must send the tool result back to the model")
            ?? Expect(approval.Rule == "default-side-effect", $"rule {approval.Rule}");
    }

    private static async Task<string?> Reject(RunsFixture f, string agent)
    {
        var events = await f.RunAgentAsync(agent, f.Workspace, f.Erin, ScriptedTurn.Call("ticket_close", "m3", Args(("id", "T-10"), ("note", "x"))), ScriptedTurn.Say("Không đóng."));
        var runId = events[0].RunId;
        var approval = (await f.As(f.Erin, m => m.Query(new GetRunQuery(runId)).AsTask())).Approvals.Single();
        await f.As(f.Gina, m => m.Send(new DecideApprovalCommand(approval.Id, false)).AsTask());
        await f.WaitAsync(runId);
        var detail = await f.As(f.Erin, m => m.Query(new GetRunQuery(runId)).AsTask());
        var model = (ScriptedChatClient)f.Model.Current;
        var toModel = model.Requests.Count == 2 ? string.Join(" ", model.Requests[1].Messages.SelectMany(m => m.Contents).OfType<Microsoft.Extensions.AI.FunctionResultContent>().Select(r => r.Result?.ToString())) : "";
        return Expect(detail.Run.Status == RunStatus.Completed, $"after rejection: {detail.Run.Status}")
            ?? Expect(toModel.Length > 0, "the model was not told the call was rejected");
    }

    private static async Task<string?> Deny(RunsFixture f, string agent)
    {
        var events = await f.RunAgentAsync(agent, f.Workspace, f.Erin, ScriptedTurn.Call("ticket_delete", "m4", Args(("id", "T-11"))), ScriptedTurn.Say("Không xoá được."));
        var denied = events.OfType<ToolCallCompleted>().SingleOrDefault();
        var audit = await f.As(f.Gina, m => m.Query(new ListAuditQuery(f.Workspace, 500)).AsTask());
        var entries = audit.Count(a => a.Action == "gov.ToolDeny" && a.Detail.Contains(events[0].RunId, StringComparison.Ordinal));
        return Expect(denied is { IsError: true } && denied.ResultJson.Contains("GOV_DENIED", StringComparison.Ordinal), "ticket_delete not denied for the MAF agent")
            ?? Expect(events[^1] is RunFinished, "run must continue after a denied tool")
            ?? Expect(entries == 1, $"deny audited {entries} times (expected once per call)");
    }

    private static async Task<string?> Kill(RunsFixture f, string agent)
    {
        await f.As(f.Gina, m => m.Send(new SetKillSwitchCommand(f.Workspace, true, "MAF")).AsTask());
        var events = await f.RunAgentAsync(agent, f.Workspace, f.Erin, ScriptedTurn.Say("không được chạy"));
        await f.As(f.Gina, m => m.Send(new SetKillSwitchCommand(f.Workspace, false, "xong")).AsTask());
        return Expect(events.OfType<RunFailed>().SingleOrDefault()?.Code == "GOV_KILL_SWITCH", "kill switch did not stop the MAF agent");
    }

    private static async Task<string?> Chat(RunsFixture f, string agent)
    {
        var (turn, events) = await f.ChatAsync(f.Erin, new StartChatCommand(f.Workspace, agent, null, null, "Chào trợ lý MAF", []), ScriptedTurn.Say("Chào bạn, tôi là MAF."));
        var detail = await f.As(f.Erin, m => m.Query(new GetThreadQuery(turn.ThreadId)).AsTask());
        return Expect(events[^1] is RunFinished, "chat turn") ?? Expect(detail.Messages.Any(m => m.Role == "assistant" && m.Text == "Chào bạn, tôi là MAF."), "MAF answer not stored in the thread");
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;
}
