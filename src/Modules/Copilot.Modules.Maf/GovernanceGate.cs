using Copilot.Harness;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Maf;

/// <summary>Copilot's tool middleware chain for one MAF tool call (first non-Allow decision wins).</summary>
public sealed class GovernanceGate(IEnumerable<IToolMiddleware> middleware, RunCheckpoint run, IReadOnlyList<AIFunction> tools)
{
    private readonly IToolMiddleware[] _chain = [.. middleware.OrderBy(m => m.Order)];

    public async ValueTask<ToolDecision> DecideAsync(FunctionCallContent call, CancellationToken ct)
    {
        var tool = tools.FirstOrDefault(t => t.Name == call.Name);
        var context = new ToolCallContext(run.RunId, run.Agent, run.UserId, call.CallId, call.Name,
            call.Arguments?.AsReadOnly() ?? new Dictionary<string, object?>().AsReadOnly(), tool is not null && ToolMetadata.IsSideEffect(tool), run.WorkspaceId, run.Environment);
        foreach (var m in _chain)
            if (await m.DecideAsync(context, ct) is { Kind: not ToolDecisionKind.Allow } decision) return decision;
        return ToolDecision.Allow;
    }
}
