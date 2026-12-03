using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Harness.Testing;
using Copilot.Modules.Governance.Commands;
using Copilot.Modules.Governance.Policies;
using Copilot.Modules.Runs.Commands;
using Copilot.Modules.Runs.Persistence;
using Copilot.Modules.Runs.Recording;
using Npgsql;

namespace Copilot.Scenarios;

public static partial class RunScenarios
{
    private const string Policy = """
        apiVersion: governance.toolkit/v1
        name: ops-policy
        default_action: allow
        rules:
          - name: no-delete
            condition: "tool_name == 'ticket_delete'"
            action: deny
            priority: 100
          - name: safe-close
            condition: "tool_name == 'ticket_close' and args.id in ['T-safe', 'T-test']"
            action: allow
            priority: 90
          - name: tie-allow
            condition: "tool_name == 'weather_get' and city == 'Huế'"
            action: allow
            priority: 50
          - name: tie-warn
            condition: "tool_name == 'weather_get' and not (city != 'Huế')"
            action: warn
            priority: 50
        """;

    public static IEnumerable<Scenario> All(ScratchDatabase db, string policiesRoot)
    {
        var f = new RunsFixture(db);
        yield return new("runs_seed", async () => { await f.SeedAsync(); return null; });
        yield return new("policy_yaml_parse_and_validate", () => PolicyParsing(f, policiesRoot));
        yield return new("policy_engine_decisions", () => Decisions(f));
        yield return new("run_and_events_persisted", () => Persisted(f));
        yield return new("runs_and_usage_scoped_by_role", () => ScopedByRole(f));
        yield return new("run_queue_claims_once", () => QueueClaimsOnce(f));
        yield return new("run_replay_from_step", () => Replay(f));
        yield return new("approval_edits_args_and_resumes", () => Approve(f));
        yield return new("rejection_continues_run", () => Reject(f));
        yield return new("policy_deny_audited", () => Deny(f));
        yield return new("kill_switch_stops_runs_and_resumes", () => KillSwitch(f));
        yield return new("cancel_suspended_run", () => Cancel(f));
        yield return new("interrupted_sweep_and_resume", () => Interrupted(f));
        yield return new("personal_runs_private", () => Personal(f));
        yield return new("environment_daily_budget", () => Budget(f));
        yield return new("mcp_session_tools_governed_and_recorded", () => McpSession(f));
        yield return new("mcp_sessions_bad_input_workspace_and_close", () => McpEdges(f));
        yield return new("mcp_ask_agent_answers_on_harness_model", () => McpAskAgent(f));
        yield return new("mcp_oauth_code_becomes_one_key", () => McpOAuthFlow(f));
        yield return new("mcp_hooks_store_app_conversation", () => McpHooks(f));
        foreach (var s in McpContextScenarios(f)) yield return s;
        yield return new("public_status_anonymous_aggregates", () => PublicStatus(f));
        yield return new("connector_tool_runs_under_agent_loop", () => ConnectorTool(f));
        yield return new("connector_tool_approval_after_session_expired", () => ConnectorApproval(f));
        foreach (var scenario in ChatScenarios.All(f)) yield return scenario;
        foreach (var scenario in MafScenarios.All(f)) yield return scenario;
        foreach (var scenario in KnowledgeScenarios.All(f)) yield return scenario;
        foreach (var scenario in ProfileScenarios.All(f)) yield return scenario;
        foreach (var scenario in TasksScenarios.All(f)) yield return scenario;
        foreach (var scenario in TasksJournalScenarios.All(f)) yield return scenario;
        foreach (var scenario in TasksHistoryScenarios.All(f)) yield return scenario;
        foreach (var scenario in TasksReportsScenarios.All(f)) yield return scenario;
        foreach (var scenario in TasksGitHubScenarios.All(f)) yield return scenario;
        foreach (var scenario in TasksJiraScenarios.All(f)) yield return scenario;
        foreach (var scenario in TasksHistoryCrossScenarios.All(f, id => TasksGitHubScenarios.MergeOnFakeGitHubAsync(f, id))) yield return scenario;
        foreach (var scenario in TasksQualityScenarios.All(f)) yield return scenario;
    }

    private static Dictionary<string, object?> Args(params (string K, object? V)[] kv) => kv.ToDictionary(x => x.K, x => x.V);

    private static async Task<string?> PolicyParsing(RunsFixture f, string policiesRoot)
    {
        var maestro = PolicyYaml.Parse(await File.ReadAllTextAsync(Path.Combine(policiesRoot, "maestro.enforce.yaml")));
        var version = await f.As(f.Gina, m => m.Send(new SetPolicyCommand(f.Workspace, Policy)).AsTask());
        var unknown = await Throws<ValidationException>(() => f.As(f.Gina, m => m.Send(new SetPolicyCommand(f.Workspace, "rules:\n  - name: x\n    condition: \"a == 'b'\"\n    action: block\n")).AsTask()));
        var badCond = await Throws<ValidationException>(() => f.As(f.Gina, m => m.Send(new SetPolicyCommand(f.Workspace, "rules:\n  - name: x\n    condition: \"a = 'b'\"\n    action: deny\n")).AsTask()));
        var viewer = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new SetPolicyCommand(f.Workspace, Policy)).AsTask()));
        var nested = ConditionParser.Parse("tool_name == 'x' and (a != 'b' or c in ['d', 'e'])");
        bool Eval(Dictionary<string, string> vars) => nested.Evaluate(n => vars.GetValueOrDefault(n));
        return Expect(maestro.Rules.Count == 6 && maestro.DefaultAction == PolicyAction.Allow, $"maestro.enforce.yaml: {maestro.Rules.Count} rules")
            ?? Expect(version == 1, "version") ?? Expect(unknown?.Metadata["yaml"].Contains("block", StringComparison.Ordinal) == true, "unknown action accepted")
            ?? Expect(badCond is not null, "'=' accepted as a comparison") ?? Expect(viewer is not null, "viewer changed the policy")
            ?? Expect(Eval(new() { ["tool_name"] = "x", ["a"] = "b", ["c"] = "e" }) && !Eval(new() { ["tool_name"] = "x", ["a"] = "b", ["c"] = "z" }), "nested condition");
    }

    private static async Task<string?> Decisions(RunsFixture f)
    {
        Task<PolicyVerdict> Eval(string tool, bool sideEffect, string args) =>
            f.As(f.Frank, m => m.Query(new EvaluatePolicyQuery(f.Workspace, tool, sideEffect, "ops", args)).AsTask());
        var delete = await Eval("ticket_delete", true, "{}");
        var safe = await Eval("ticket_close", true, """{"id":"T-safe"}""");
        var other = await Eval("ticket_close", true, """{"id":"T-1"}""");
        var tie = await Eval("weather_get", false, """{"city":"Huế"}""");
        var plain = await Eval("weather_get", false, """{"city":"Vinh"}""");
        return Expect(delete is { Action: PolicyAction.Deny, Rule: "no-delete" }, $"delete: {delete.Action}")
            ?? Expect(safe is { Action: PolicyAction.Allow, Rule: "safe-close" }, "an explicit allow rule must beat the side-effect default")
            ?? Expect(other is { Action: PolicyAction.RequireApproval, Rule: PolicyEngine.DefaultSideEffectRule }, $"side effect without rule: {other.Action}")
            ?? Expect(tie is { Action: PolicyAction.Warn, Rule: "tie-warn" }, $"same priority must pick the more restrictive: {tie.Rule}")
            ?? Expect(plain is { Action: PolicyAction.Allow, Rule: "default" }, "default allow");
    }

    private static async Task<string?> Persisted(RunsFixture f)
    {
        var events = await f.RunAsync(f.Workspace, f.Erin, ScriptedTurn.Call("weather_get", "c1", Args(("city", "Vinh"))), ScriptedTurn.Say("Trời nắng."));
        var runId = events[0].RunId;
        var detail = await f.As(f.Gina, m => m.Query(new GetRunQuery(runId)).AsTask());
        var tail = await f.As(f.Gina, m => m.Query(new GetRunQuery(runId, 3)).AsTask());
        var list = await f.As(f.Gina, m => m.Query(new ListRunsQuery(f.Workspace)).AsTask());
        var seqs = detail.Events.Select(e => e.Seq).ToList();
        return Expect(detail.Run.Status == RunStatus.Completed && detail.Run.InputTokens > 0, $"status {detail.Run.Status}")
            ?? Expect(seqs.SequenceEqual(Enumerable.Range(1, events.Count).Select(i => (long)i)), "event seq must be 1..n without gaps")
            ?? Expect(detail.Events[0].Type == nameof(RunStarted) && detail.Events[^1].Type == nameof(RunFinished), "first/last event")
            ?? Expect(detail.Events.Any(e => e.Type == nameof(TextDelta) && e.Payload.Contains("Trời nắng", StringComparison.Ordinal)), "text not stored")
            ?? Expect(tail.Events.All(e => e.Seq > 3) && tail.Events.Count == events.Count - 3, "after_seq replay")
            ?? Expect(list.Any(r => r.Id == runId), "run not listed");
    }

    private static async Task<string?> ScopedByRole(RunsFixture f)
    {
        var mine = (await f.RunAsync(f.Workspace, f.Frank, ScriptedTurn.Say("của Frank")))[0].RunId;
        var other = (await f.RunAsync(f.Workspace, f.Erin, ScriptedTurn.Say("của Erin")))[0].RunId;
        var memberList = await f.As(f.Frank, m => m.Query(new ListRunsQuery(f.Workspace)).AsTask());
        var adminList = await f.As(f.Gina, m => m.Query(new ListRunsQuery(f.Workspace)).AsTask());
        var peek = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Query(new GetRunQuery(other)).AsTask()));
        var memberUsage = await f.As(f.Frank, m => m.Query(new GetUsageQuery(f.Workspace)).AsTask());
        var adminUsage = await f.As(f.Gina, m => m.Query(new GetUsageQuery(f.Workspace)).AsTask());
        var adminMine = await f.As(f.Gina, m => m.Query(new GetUsageQuery(f.Workspace, Mine: true)).AsTask());
        return Expect(memberList.Any(r => r.Id == mine) && memberList.All(r => r.UserId == f.Frank), $"member list: {memberList.Count} runs")
            ?? Expect(adminList.Any(r => r.Id == mine) && adminList.Any(r => r.Id == other), "admin does not see everyone's runs")
            ?? Expect(peek is not null, "member read someone else's run")
            ?? Expect(!memberUsage.WorkspaceWide && memberUsage.Rows.All(r => r.UserId == f.Frank), "member usage not limited to self")
            ?? Expect(adminUsage.WorkspaceWide && adminUsage.Rows.Any(r => r.UserId == f.Erin), "admin usage not workspace-wide")
            ?? Expect(!adminMine.WorkspaceWide && adminMine.Rows.All(r => r.UserId == f.Gina), "Mine ignored");
    }

    private static async Task<string?> Approve(RunsFixture f)
    {
        var events = await f.RunAsync(f.Workspace, f.Erin, ScriptedTurn.Call("ticket_close", "c1", Args(("id", "T-1"), ("note", "gốc"))), ScriptedTurn.Say("Đã đóng."));
        var runId = events[0].RunId;
        var pending = (await f.As(f.Erin, m => m.Query(new GetRunQuery(runId)).AsTask())).Approvals.Single();
        var viewer = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new DecideApprovalCommand(pending.Id, true)).AsTask()));
        var badJson = await Throws<ValidationException>(() => f.As(f.Erin, m => m.Send(new DecideApprovalCommand(pending.Id, true, "[1]")).AsTask()));
        await f.As(f.Erin, m => m.Send(new DecideApprovalCommand(pending.Id, true, """{"id":"T-1","note":"đã sửa"}""")).AsTask());
        var twice = await Throws<ConflictException>(() => f.As(f.Gina, m => m.Send(new DecideApprovalCommand(pending.Id, false)).AsTask()));
        await f.WaitAsync(runId);
        var detail = await f.As(f.Erin, m => m.Query(new GetRunQuery(runId)).AsTask());
        var result = detail.Events.FirstOrDefault(e => e.Type == nameof(ToolCallCompleted))?.Payload ?? "";
        var audit = await f.As(f.Gina, m => m.Query(new ListAuditQuery(f.Workspace)).AsTask());
        return Expect(events[^1] is RunSuspended && pending is { Status: ApprovalStatus.Pending, Rule: PolicyEngine.DefaultSideEffectRule }, "run did not wait for approval")
            ?? Expect(viewer is not null, "viewer approved") ?? Expect(badJson is not null, "non-object override accepted")
            ?? Expect(twice?.Reason == "GOV_APPROVAL_DECIDED", "second decision accepted")
            ?? Expect(detail.Run.Status == RunStatus.Completed, $"background resume ended {detail.Run.Status}")
            ?? Expect(result.Contains("đã sửa", StringComparison.Ordinal), $"edited arguments not used: {result}")
            ?? Expect(detail.Approvals.Single() is { Status: ApprovalStatus.Approved } a && a.DecidedBy == f.Erin, "approval row")
            ?? Expect(audit.Any(x => x.Action == "gov.ApprovalGranted") && audit.Any(x => x.Action == "gov.ToolRequireApproval"), "audit missing");
    }

    private static async Task<string?> Reject(RunsFixture f)
    {
        var events = await f.RunAsync(f.Workspace, f.Erin, ScriptedTurn.Call("ticket_close", "c1", Args(("id", "T-2"), ("note", "x"))), ScriptedTurn.Say("Không đóng được."));
        var runId = events[0].RunId;
        var pending = (await f.As(f.Erin, m => m.Query(new GetRunQuery(runId)).AsTask())).Approvals.Single();
        await f.As(f.Gina, m => m.Send(new DecideApprovalCommand(pending.Id, false)).AsTask());
        await f.WaitAsync(runId);
        var detail = await f.As(f.Erin, m => m.Query(new GetRunQuery(runId)).AsTask());
        var result = detail.Events.FirstOrDefault(e => e.Type == nameof(ToolCallCompleted))?.Payload ?? "";
        return Expect(result.Contains("GOV_REJECTED", StringComparison.Ordinal), $"result {result}") ?? Expect(detail.Run.Status == RunStatus.Completed, $"status {detail.Run.Status}");
    }

    private static async Task<string?> Deny(RunsFixture f)
    {
        var events = await f.RunAsync(f.Workspace, f.Erin, ScriptedTurn.Call("ticket_delete", "c1", Args(("id", "T-3"))), ScriptedTurn.Say("Không được xoá."));
        var denied = events.OfType<ToolCallCompleted>().SingleOrDefault();
        var audit = await f.As(f.Gina, m => m.Query(new ListAuditQuery(f.Workspace)).AsTask());
        return Expect(denied is { IsError: true } && denied.ResultJson.Contains("GOV_DENIED", StringComparison.Ordinal), "ticket_delete not denied")
            ?? Expect(audit.Any(a => a.Action == "gov.ToolDeny" && a.Target == "ticket_delete" && a.Detail.Contains("no-delete", StringComparison.Ordinal)), "deny not audited");
    }

    private static string? Expect(bool condition, string message) => condition ? null : message;

    private static async Task<T?> Throws<T>(Func<Task> body) where T : Exception
    {
        try { await body(); return null; }
        catch (T e) { return e; }
    }
}
