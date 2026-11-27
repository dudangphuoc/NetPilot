using Copilot.Harness;
using Copilot.Modules.Governance.Commands;
using Copilot.Modules.Providers.Connectors;
using Copilot.Modules.Runs.Commands;
using Copilot.Modules.Runs.Persistence;
using Microsoft.Extensions.AI;

namespace Copilot.Scenarios;

public static partial class RunScenarios
{
    private static readonly string Tokens = new GitHubTokens("ghu_scenario", null, null, null).ToJson();

    private static CopilotConnectorChatClient CopilotModel(RunsFixture f, ToolConnector sidecar) =>
        new(sidecar, new GitHubTokenSource(null!, null!, null!, f.Get<Copilot.Security.IClock>()), Guid.CreateVersion7(), Tokens, "gpt-5-mini");

    /// <summary>CON-06: the Copilot session calls an agent tool; AgentLoop runs it (events, governance) and the paused
    /// session continues with the result.</summary>
    private static async Task<string?> ConnectorTool(RunsFixture f)
    {
        var sidecar = new ToolConnector("weather_get", """{"city":"Huế"}""");
        f.Model.Current = CopilotModel(f, sidecar);
        var request = new RunRequest("ops", "thread-" + Guid.CreateVersion7(), [new ChatMessage(ChatRole.User, "thời tiết Huế?")], [], f.Erin.ToString(), f.Workspace.ToString());
        var events = await Fixture.Collect(f.Get<IAgentRunner>().RunAsync(request, default));
        var declared = sidecar.Requests[0].Tools.Select(t => t.Name).ToList();
        var text = string.Concat(events.OfType<TextDelta>().Select(d => d.Delta));
        return Expect(declared.Contains("weather_get") && declared.Contains("ticket_close"), $"tools declared: {string.Join(',', declared)}")
            ?? Expect(events.OfType<ToolCallStarted>().SingleOrDefault()?.Tool == "weather_get", "tool call not run by AgentLoop")
            ?? Expect(events.OfType<ToolCallCompleted>().Single() is { IsError: false } c && c.ResultJson.Contains("31", StringComparison.Ordinal), "tool result")
            ?? Expect(sidecar.Continued == 1 && sidecar.Restarted == 0, $"continued {sidecar.Continued}, restarted {sidecar.Restarted}")
            ?? Expect(text.StartsWith("kết quả: ", StringComparison.Ordinal) && text.Contains("31", StringComparison.Ordinal), $"answer '{text}'")
            ?? Expect(events[^1] is RunFinished, $"run ended with {events[^1].GetType().Name}");
    }

    /// <summary>CON-06: a side-effect tool asked by Copilot waits for approval like any other; when the paused session is
    /// gone by then, the conversation (with the tool result) starts a new session.</summary>
    private static async Task<string?> ConnectorApproval(RunsFixture f)
    {
        var sidecar = new ToolConnector("ticket_close", """{"id":"T-9","note":"copilot"}""");
        f.Model.Current = CopilotModel(f, sidecar);
        var request = new RunRequest("ops", "thread-" + Guid.CreateVersion7(), [new ChatMessage(ChatRole.User, "đóng T-9")], [], f.Erin.ToString(), f.Workspace.ToString());
        var events = await Fixture.Collect(f.Get<IAgentRunner>().RunAsync(request, default));
        var runId = events[0].RunId;
        var pending = (await f.As(f.Erin, m => m.Query(new GetRunQuery(runId)).AsTask())).Approvals.Single();
        sidecar.Forget();
        await f.As(f.Erin, m => m.Send(new DecideApprovalCommand(pending.Id, true)).AsTask());
        await f.WaitAsync(runId);
        var detail = await f.As(f.Erin, m => m.Query(new GetRunQuery(runId)).AsTask());
        var text = string.Concat(detail.Events.Where(e => e.Type == nameof(TextDelta)).Select(e => e.Payload));
        return Expect(events[^1] is RunSuspended, $"run did not wait for approval: {events[^1].GetType().Name}")
            ?? Expect(detail.Run.Status == RunStatus.Completed, $"resumed run ended {detail.Run.Status}")
            ?? Expect(sidecar.Restarted == 1 && sidecar.Continued == 0, $"continued {sidecar.Continued}, restarted {sidecar.Restarted}")
            ?? Expect(text.Contains("từ bản ghi", StringComparison.Ordinal) && text.Contains("closed", StringComparison.Ordinal), $"answer '{text}'");
    }
}
