using System.Runtime.CompilerServices;
using System.Text.Json;
using Copilot.Harness;
using Copilot.Maf.Sdk;
using Copilot.Security;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Maf;

/// <summary>Runs a registered MAF agent (C-19, 20/04 §10) with Copilot's run model: RunEvents, checkpoints, BYOK,
/// governed tools (MEAI tool approvals); history lives in the checkpoint, each pass uses a fresh MAF session.</summary>
public sealed partial class MafLoop(MafRegistry registry, IChatClient chat, ToolCatalog tools, IEnumerable<IToolMiddleware> toolMiddleware,
    IEnumerable<IRunMiddleware> runMiddleware, IRunStore store, IClock clock, IServiceProvider services)
{
    public async IAsyncEnumerable<RunEvent> RunAsync(RunRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        var reg = registry.Find(request.Agent);
        var run = new RunCheckpoint
        {
            RunId = request.RunId ?? Guid.CreateVersion7().ToString(), ThreadId = request.ThreadId, Agent = request.Agent, UserId = request.UserId,
            WorkspaceId = request.WorkspaceId, AgentVersion = reg?.Version ?? 0,
            Environment = request.Environment is { } name && RunEnvironment.IsKnown(name) ? name : RunEnvironment.Prod,
        };
        yield return new RunStarted(run.RunId, ++run.Seq, clock.UtcNow, run.ThreadId, run.Agent);
        if (reg is null || await GateAsync(run, ct) is { Continue: false })
        {
            yield return await FailAsync(run, reg is null ? "AGENT_NOT_FOUND" : _gate.Code, reg is null ? $"No MAF agent '{request.Agent}'" : _gate.Message, ct);
            yield break;
        }
        run.Messages.AddRange(request.Input);
        await store.SaveAsync(run, ct);
        await foreach (var e in DriveAsync(run, reg, request.Input, ct)) yield return e;
    }

    public async IAsyncEnumerable<RunEvent> ResumeAsync(ResumeRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        var run = await store.LoadAsync(request.RunId, ct);
        if (run is not { Status: RunStatus.Suspended or RunStatus.Interrupted })
        {
            yield return new RunFailed(request.RunId, 0, clock.UtcNow, "RUN_NOT_SUSPENDED", $"Run '{request.RunId}' is not waiting");
            yield break;
        }
        var reg = registry.Find($"{run.Agent.Split('@')[0]}@{run.AgentVersion}");
        if (reg is null || await GateAsync(run, ct) is { Continue: false })
        {
            yield return await FailAsync(run, reg is null ? "AGENT_NOT_FOUND" : _gate.Code, reg is null ? $"No MAF agent '{run.Agent}'" : _gate.Message, ct);
            yield break;
        }
        foreach (var d in request.Approvals)
        {
            if (run.Pending.FirstOrDefault(p => p.ApprovalId == d.ApprovalId && p.Kind == "approval") is not { } p) continue;
            run.Pending.Remove(p);
            run.Pending.Add(p with { Kind = d.Approved ? AutoAllow : AutoDeny, ArgsJson = d.Approved ? d.ArgsJsonOverride ?? p.ArgsJson : p.ArgsJson,
                Rule = d.Approved ? p.Rule : $"Rejected by {d.DecidedBy}" });
            yield return new ApprovalResolved(run.RunId, ++run.Seq, clock.UtcNow, d.ApprovalId, d.Approved, d.DecidedBy);
        }
        if (run.Pending.Any(p => p.Kind == "approval"))
        {
            yield return await SuspendAsync(run, ct);
            yield break;
        }
        await foreach (var e in DriveAsync(run, reg, [], ct)) yield return e;
    }

    public const string AutoAllow = "maf-allow";
    public const string AutoDeny = "maf-deny";

    private RunGate _gate = RunGate.Open;

    private async ValueTask<RunGate> GateAsync(RunCheckpoint run, CancellationToken ct)
    {
        foreach (var m in runMiddleware)
            if (await m.BeforeRunAsync(run, ct) is { Continue: false } closed) return _gate = closed;
        return _gate = RunGate.Open;
    }

    /// <summary>Every tool is ApprovalRequired: MAF's function-invoking client turns each call into an approval request and
    /// Copilot governance answers it (allow / deny automatically, or a person).</summary>
    private async Task<(AIAgent Agent, GovernanceGate Gate)> BuildAsync(RunCheckpoint run, MafAgentRegistration reg, CancellationToken ct)
    {
        var scope = new ProviderScope(Guid.TryParse(run.WorkspaceId, out var ws) ? ws : null, Guid.TryParse(run.UserId, out var u) ? u : null, run.RunId,
            ThreadId: Guid.TryParse(run.ThreadId, out var thread) ? thread : null);
        var resolved = await tools.ResolveAsync(reg.Tools, scope, ct);
        var gated = resolved.Select(t => (AITool)new ApprovalRequiredAIFunction(new ScopedFunction(t, scope))).ToList();
        var context = new MafAgentContext(new ScopedChatClient(chat, scope), gated, services, run.WorkspaceId, run.UserId);
        return (reg.Create(context), new GovernanceGate(toolMiddleware, run, resolved));
    }
}
