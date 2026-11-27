using Microsoft.Extensions.AI;

namespace Copilot.Harness;

/// <summary>Runs one tool with a timeout and the caller's ProviderScope in an <c>agent.tool_call</c> span;
/// failures become TOOL_TIMEOUT / TOOL_FAILED (shared by AgentLoop and the MCP server).</summary>
public static class ToolInvoker
{
    public static async ValueTask<(string Json, bool IsError)> InvokeAsync(AIFunction tool, IDictionary<string, object?>? args, ProviderScope scope, int timeoutSeconds, CancellationToken ct)
    {
        using var activity = HarnessTelemetry.Start("agent.tool_call", scope.RunId ?? "");
        activity?.SetTag("gen_ai.tool.name", tool.Name);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
        try { return (ToolJson.Value(await tool.InvokeAsync(new AIFunctionArguments(args) { Context = new Dictionary<object, object?> { [ProviderScope.Key] = scope } }, timeout.Token)), false); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            HarnessTelemetry.Fail(activity, "TOOL_TIMEOUT");
            return (ToolJson.Error("TOOL_TIMEOUT", $"{tool.Name} exceeded {timeoutSeconds}s"), true);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            HarnessTelemetry.Fail(activity, "TOOL_FAILED", e.Message);
            return (ToolJson.Error("TOOL_FAILED", e.Message), true);
        }
    }
}
