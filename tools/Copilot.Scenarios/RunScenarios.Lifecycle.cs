using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Harness.Testing;
using Copilot.Modules.Governance.Commands;
using Copilot.Modules.Runs.Commands;
using Copilot.Modules.Runs.Recording;
using Npgsql;

namespace Copilot.Scenarios;

public static partial class RunScenarios
{
    private static async Task<string?> KillSwitch(RunsFixture f)
    {
        var suspended = await f.RunAsync(f.Workspace, f.Erin, ScriptedTurn.Call("ticket_close", "c1", Args(("id", "T-4"), ("note", "x"))), ScriptedTurn.Say("x"));
        var pending = (await f.As(f.Erin, m => m.Query(new GetRunQuery(suspended[0].RunId)).AsTask())).Approvals.Single();
        var instance = await Throws<ForbiddenException>(() => f.As(f.Gina, m => m.Send(new SetKillSwitchCommand(null, true, "thử")).AsTask()));
        await f.As(f.Gina, m => m.Send(new SetKillSwitchCommand(f.Workspace, true, "sự cố")).AsTask());
        var blocked = await f.RunAsync(f.Workspace, f.Erin, ScriptedTurn.Say("không được chạy"));
        await f.As(f.Erin, m => m.Send(new DecideApprovalCommand(pending.Id, true)).AsTask());
        await f.WaitAsync(suspended[0].RunId);
        var resumed = await f.As(f.Erin, m => m.Query(new GetRunQuery(suspended[0].RunId)).AsTask());
        var view = await f.As(f.Frank, m => m.Query(new GetGovernanceQuery(f.Workspace)).AsTask());
        await f.As(f.Gina, m => m.Send(new SetKillSwitchCommand(f.Workspace, false, "xong")).AsTask());
        var after = await f.RunAsync(f.Workspace, f.Erin, ScriptedTurn.Say("chạy lại được"));
        return Expect(instance?.Reason == "GOV_FORBIDDEN", "workspace admin toggled the instance switch")
            ?? Expect(blocked.OfType<RunFailed>().SingleOrDefault()?.Code == "GOV_KILL_SWITCH", "new run not stopped")
            ?? Expect(resumed.Events.Any(e => e.Type == nameof(RunFailed) && e.Payload.Contains("GOV_KILL_SWITCH", StringComparison.Ordinal)), "resume not stopped")
            ?? Expect(view.WorkspaceKilled && !view.InstanceKilled, "governance view")
            ?? Expect(after.OfType<RunFinished>().Any(), "switch off did not restore runs");
    }

    private static async Task<string?> Cancel(RunsFixture f)
    {
        var events = await f.RunAsync(f.Workspace, f.Erin, ScriptedTurn.Call("ticket_close", "c1", Args(("id", "T-5"), ("note", "x"))), ScriptedTurn.Say("x"));
        var runId = events[0].RunId;
        var viewer = await Throws<ForbiddenException>(() => f.As(f.Frank, m => m.Send(new CancelRunCommand(runId)).AsTask()));
        await f.As(f.Erin, m => m.Send(new CancelRunCommand(runId)).AsTask());
        var again = await Throws<PreconditionException>(() => f.As(f.Erin, m => m.Send(new CancelRunCommand(runId)).AsTask()));
        var detail = await f.As(f.Erin, m => m.Query(new GetRunQuery(runId)).AsTask());
        return Expect(viewer is not null, "viewer cancelled") ?? Expect(detail.Run.Status == RunStatus.Cancelled, $"status {detail.Run.Status}")
            ?? Expect(detail.Events[^1].Payload.Contains("RUN_CANCELLED", StringComparison.Ordinal), "cancel event") ?? Expect(again?.Reason == "RUN_ALREADY_ENDED", "cancel twice");
    }

    private static async Task<string?> Interrupted(RunsFixture f)
    {
        var events = await f.RunAsync(f.Workspace, f.Erin, ScriptedTurn.Say("bước 1"), ScriptedTurn.Say("bước 2 sau khi khởi động lại"));
        var runId = events[0].RunId;
        var store = f.Get<IRunStore>();
        var run = (await store.LoadAsync(runId, default))!;
        run.Status = RunStatus.Running;
        run.Seq -= 3;
        await store.SaveAsync(run, default);
        await using (var conn = new NpgsqlConnection(f.Connection))
        {
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand("UPDATE runs.runs SET heartbeat_at = now() - interval '10 minutes' WHERE id = @id", conn);
            cmd.Parameters.AddWithValue("id", runId);
            await cmd.ExecuteNonQueryAsync();
        }
        var notYet = await Throws<PreconditionException>(() => f.As(f.Erin, m => m.Send(new ResumeRunCommand(runId)).AsTask()));
        var swept = await f.Get<RunsMaintenance>().MarkInterruptedAsync(default);
        var marked = (await store.LoadAsync(runId, default))?.Status;
        await f.As(f.Erin, m => m.Send(new ResumeRunCommand(runId)).AsTask());
        await f.WaitAsync(runId);
        var detail = await f.As(f.Erin, m => m.Query(new GetRunQuery(runId)).AsTask());
        return Expect(notYet?.Reason == "RUN_NOT_INTERRUPTED", "resumed a running run") ?? Expect(swept >= 1 && marked == RunStatus.Interrupted, $"sweep: {swept}, {marked}")
            ?? Expect(detail.Run.Status == RunStatus.Completed, $"after resume: {detail.Run.Status}")
            ?? Expect(detail.Events.Any(e => e.Payload.Contains("bước 2", StringComparison.Ordinal)), "resumed run's events were lost (checkpoint seq behind the log)");
    }

    private static async Task<string?> Personal(RunsFixture f)
    {
        var events = await f.RunAsync(null, f.Erin, ScriptedTurn.Say("riêng tư"));
        var runId = events[0].RunId;
        var stranger = await Throws<NotFoundException>(() => f.As(f.Frank, m => m.Query(new GetRunQuery(runId)).AsTask()));
        var mine = await f.As(f.Erin, m => m.Query(new ListRunsQuery(null)).AsTask());
        var theirs = await f.As(f.Frank, m => m.Query(new ListRunsQuery(null)).AsTask());
        return Expect(stranger?.Reason == "RUN_NOT_FOUND", "another user read a personal run") ?? Expect(mine.Any(r => r.Id == runId), "owner cannot list it")
            ?? Expect(theirs.All(r => r.Id != runId), "personal run listed for another user");
    }
}
