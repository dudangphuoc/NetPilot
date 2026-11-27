using System.Diagnostics;
using Copilot.Cqrs;
using Copilot.Harness;
using Copilot.Modules.Identity.Access;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Tools.Catalog;

/// <summary>Run one tool with given arguments, without a model (Admin Dashboard "thử tool"). A side-effect tool runs
/// only with ConfirmSideEffect.</summary>
[RequiresPermission("tool.write")]
public sealed record TestToolCommand(Guid WorkspaceId, string Name, string ArgumentsJson, bool ConfirmSideEffect) : ICommand<ToolTestResult>;

/// <summary>Handles <see cref="TestToolCommand"/>.</summary>
public sealed class TestToolCommandHandler(ToolCatalog catalog, ICurrentUser user) : ICommandHandler<TestToolCommand, ToolTestResult>
{
    public async ValueTask<ToolTestResult> Handle(TestToolCommand c, CancellationToken ct)
    {
        var scope = new ProviderScope(c.WorkspaceId, user.UserId);
        var tool = (await catalog.AvailableAsync(scope, ct)).FirstOrDefault(t => t.Name == c.Name)
            ?? throw new NotFoundException("TOOL_NOT_FOUND", $"No tool '{c.Name}' in this workspace");
        if (ToolMetadata.IsSideEffect(tool) && !c.ConfirmSideEffect)
            throw new PreconditionException("TOOL_CONFIRM_REQUIRED", $"'{c.Name}' changes state; resend with confirm_side_effect");
        var args = string.IsNullOrWhiteSpace(c.ArgumentsJson) ? [] : ToolJson.ParseArguments(c.ArgumentsJson);
        var started = Stopwatch.GetTimestamp();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(60));
        try
        {
            var result = await tool.InvokeAsync(new AIFunctionArguments(args) { Context = new Dictionary<object, object?> { [ProviderScope.Key] = scope } }, timeout.Token);
            return new ToolTestResult(ToolJson.Value(result), false, Elapsed(started));
        }
        catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            return new ToolTestResult(ToolJson.Error("TOOL_FAILED", e.Message), true, Elapsed(started));
        }
    }

    private static long Elapsed(long started) => (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds;
}
