using Copilot.Harness;
using Copilot.Harness.Testing;
using Microsoft.Extensions.AI;

namespace Copilot.Scenarios;

public static partial class HarnessScenarios
{
    private sealed class FakeProfile : IRunMiddleware
    {
        public ValueTask<RunGate> BeforeRunAsync(RunCheckpoint run, CancellationToken cancellationToken)
        {
            run.Profile["name"] = "Lan";
            run.Profile["instructions"] = "Luôn trả lời ngắn";
            return ValueTask.FromResult(RunGate.Open);
        }
    }

    private static AgentLoop SnapshotLoop(IChatClient model, IRunStore store, string body, int version) =>
        new(model, new InMemoryAgentCatalog([new AgentDefinition("auto", 1, "Copilot", "{{> expert}}", [], ["ticket_*"], true, new(),
                Partials: new Dictionary<string, string> { ["expert"] = body }, Dynamic: true, PartialVersions: new Dictionary<string, int> { ["expert"] = version })]),
            new ToolCatalog(SampleTools.All()), [new SideEffectApproval()], [new FakeProfile()], store, new TemplateRenderer(), new Copilot.Security.SystemClock(TimeProvider.System));

    private static async Task<string?> PromptSnapshotSurvivesTemplateEdit()
    {
        var store = new InMemoryRunStore();
        var before = new ScriptedChatClient(ScriptedTurn.Call("ticket_close", "t1", Args("id", "T-1", "note", "")));
        var first = await Fixture.Collect(SnapshotLoop(before, store, "v3 cho {{profile.name}}: {{profile.instructions}}", 3)
            .RunAsync(new RunRequest("auto", "t", [new ChatMessage(ChatRole.User, "đóng T-1")], []), default));
        var approval = first.OfType<ApprovalRequested>().Single();
        var after = new ScriptedChatClient(ScriptedTurn.Say("xong"));
        await Fixture.Collect(SnapshotLoop(after, store, "v4 ĐÃ SỬA", 4).ResumeAsync(new(approval.RunId, [new(approval.ApprovalId, true, "lead")], []), default));
        var run = await store.LoadAsync(approval.RunId, default);
        var promptBefore = before.Requests[0].Messages[0].Text;
        var promptAfter = after.Requests[0].Messages[0].Text;
        return Expect(promptBefore == "v3 cho Lan: Luôn trả lời ngắn", $"rendered: {promptBefore}")
            ?? Expect(promptAfter == promptBefore, $"resume re-rendered the edited template: {promptAfter}")
            ?? Expect(run?.Prompt is { Template: "{{> expert}}" } p && p.Partials.Single() is { Key: "expert", Version: 3 }, "snapshot does not record expert@3")
            ?? Expect(run?.Profile["name"] == "Lan", "profile not in checkpoint");
    }
}
