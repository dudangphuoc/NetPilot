using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Harness;
using Copilot.Modules.Governance.Policies;

namespace Copilot.Modules.Governance.Runtime;

/// <summary>The governance step of every tool call (C-13): kill switch → deny; otherwise the workspace policy decides
/// (no policy: side effects need approval). Deny, approval, warn and log decisions are audited.</summary>
public sealed class GovernanceToolMiddleware(GovernanceReader reader, AuditLog audit) : IToolMiddleware
{
    public int Order => 50;

    public async ValueTask<ToolDecision> DecideAsync(ToolCallContext call, CancellationToken cancellationToken)
    {
        var workspace = Guid.TryParse(call.WorkspaceId, out var ws) ? ws : (Guid?)null;
        var (policy, kill) = await reader.ReadAsync(workspace, cancellationToken, call.Environment);
        if (kill.Instance || kill.Workspace)
        {
            await Audit(call, workspace, "gov.ToolDenied", "kill-switch");
            return new ToolDecision(ToolDecisionKind.Deny, "kill-switch", "Tools are stopped by a kill switch");
        }
        var verdict = PolicyEngine.Evaluate(policy, new PolicyInput(call.Tool, call.SideEffect, call.Agent, Strings(call.Arguments)));
        if (verdict.Action != PolicyAction.Allow) await Audit(call, workspace, "gov.Tool" + verdict.Action, verdict.Rule);
        return verdict.Action switch
        {
            PolicyAction.Deny => new ToolDecision(ToolDecisionKind.Deny, verdict.Rule, $"Denied by policy rule '{verdict.Rule}'"),
            PolicyAction.RequireApproval => new ToolDecision(ToolDecisionKind.RequireApproval, verdict.Rule, $"Approval required by '{verdict.Rule}'"),
            _ => ToolDecision.Allow,
        };
    }

    private Task Audit(ToolCallContext call, Guid? workspace, string action, string rule) =>
        audit.WriteAsync(workspace, Guid.TryParse(call.UserId, out var u) ? u : null, action, call.Tool,
            new JsonObject { ["run_id"] = call.RunId, ["call_id"] = call.CallId, ["agent"] = call.Agent, ["rule"] = rule });

    private static Dictionary<string, string> Strings(IReadOnlyDictionary<string, object?> args) =>
        args.ToDictionary(kv => kv.Key, kv => kv.Value switch
        {
            JsonElement { ValueKind: JsonValueKind.String } e => e.GetString() ?? "",
            JsonElement e => e.GetRawText(),
            null => "",
            var v => Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) ?? "",
        });
}
