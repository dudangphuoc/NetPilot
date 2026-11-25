using Copilot.Harness;
using Copilot.Harness.Testing;
using Microsoft.Extensions.AI;

namespace Copilot.Scenarios;

public static partial class HarnessScenarios
{
    private static ScriptedChatClient CloseScript() =>
        new(ScriptedTurn.Call("ticket_close", "c1", Args("id", "T-1", "note", "xong")), ScriptedTurn.Say("Đã xử lý"));

    private static async Task<string?> ApprovalApproved()
    {
        var f = new Fixture(CloseScript());
        var before = SampleTools.Closed;
        var first = await Fixture.Collect(f.Loop.RunAsync(Fixture.Ask("đóng T-1"), default));
        var approval = first.OfType<ApprovalRequested>().SingleOrDefault();
        if (approval is null) return "no ApprovalRequested";
        if (Last<RunSuspended>(first).Reason != "awaiting_approval" || SampleTools.Closed != before) return "ran before approval";
        var second = await Fixture.Collect(f.Loop.ResumeAsync(new(approval.RunId, [new(approval.ApprovalId, true, "lead")], []), default));
        return Expect(SampleTools.Closed == before + 1, "tool not executed once")
            ?? Expect(second.OfType<ApprovalResolved>().Single().Approved, "not resolved")
            ?? Expect(Last<RunFinished>(second).Reason == "completed", "not completed")
            ?? Expect(second[0].Seq == first[^1].Seq + 1, $"seq {first[^1].Seq} -> {second[0].Seq}");
    }

    private static async Task<string?> ApprovalRejected()
    {
        var f = new Fixture(CloseScript());
        var before = SampleTools.Closed;
        var first = await Fixture.Collect(f.Loop.RunAsync(Fixture.Ask("đóng T-1"), default));
        var approval = first.OfType<ApprovalRequested>().Single();
        var second = await Fixture.Collect(f.Loop.ResumeAsync(new(approval.RunId, [new(approval.ApprovalId, false, "lead")], []), default));
        var seen = f.Model.Requests[1].Messages.Last().Contents.OfType<FunctionResultContent>().Single().Result?.ToString() ?? "";
        return Expect(SampleTools.Closed == before, "tool ran after reject")
            ?? Expect(seen.Contains("GOV_REJECTED"), $"model saw {seen}")
            ?? Expect(Last<RunFinished>(second).Reason == "completed", "not completed");
    }

    private static async Task<string?> ApprovalEditsArgs()
    {
        var f = new Fixture(CloseScript());
        var first = await Fixture.Collect(f.Loop.RunAsync(Fixture.Ask("đóng T-1"), default));
        var approval = first.OfType<ApprovalRequested>().Single();
        var edited = """{"id":"T-1","note":"đã sửa bởi lead"}""";
        var second = await Fixture.Collect(f.Loop.ResumeAsync(new(approval.RunId, [new(approval.ApprovalId, true, "lead", edited)], []), default));
        var result = second.OfType<ToolCallCompleted>().Single().ResultJson;
        return Expect(result.Contains("đã sửa bởi lead"), $"result {result}");
    }

    private static async Task<string?> DeniedTool()
    {
        var f = new Fixture(new ScriptedChatClient(ScriptedTurn.Call("ticket_delete", "c1", Args("id", "T-1")), ScriptedTurn.Say("Không xoá được")));
        var events = await Fixture.Collect(f.Loop.RunAsync(Fixture.Ask("xoá T-1"), default));
        var result = events.OfType<ToolCallCompleted>().Single();
        return Expect(result.IsError && result.ResultJson.Contains("GOV_DENIED"), result.ResultJson)
            ?? Expect(!events.OfType<RunSuspended>().Any(), "suspended on deny")
            ?? Expect(Last<RunFinished>(events).Reason == "completed", "not completed");
    }

    private static async Task<string?> ClientTool()
    {
        var nav = new ClientToolSpec("navigate", "Open a page", """{"type":"object","properties":{"path":{"type":"string"}}}""");
        var f = new Fixture(new ScriptedChatClient(ScriptedTurn.Call("navigate", "c1", Args("path", "/runs")), ScriptedTurn.Say("Đã mở")));
        var first = await Fixture.Collect(f.Loop.RunAsync(Fixture.Ask("mở trang runs", nav), default));
        var request = first.OfType<ClientToolRequested>().SingleOrDefault();
        if (request is null) return "no ClientToolRequested";
        var offered = f.Model.Requests[0].Options?.Tools?.Any(t => t.Name == "navigate") == true;
        var second = await Fixture.Collect(f.Loop.ResumeAsync(new(request.RunId, [], [new(request.CallId, """{"ok":true}""")]), default));
        return Expect(offered, "client tool not offered to model")
            ?? Expect(Last<RunSuspended>(first).Reason == "awaiting_client", "wrong suspend reason")
            ?? Expect(Last<RunFinished>(second).Reason == "completed", "not completed");
    }
}
