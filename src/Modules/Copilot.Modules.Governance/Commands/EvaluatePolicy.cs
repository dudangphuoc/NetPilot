using System.Text.Json;
using Copilot.Cqrs;
using Copilot.Modules.Governance.Policies;
using Copilot.Modules.Governance.Runtime;

namespace Copilot.Modules.Governance.Commands;

/// <summary>Dry run: what the current policy would decide for a tool call (Admin Dashboard policy editor).</summary>
[RequiresPermission("workspace.read")]
public sealed record EvaluatePolicyQuery(Guid WorkspaceId, string Tool, bool SideEffect, string Agent, string ArgumentsJson) : IQuery<PolicyVerdict>;

/// <summary>Handles <see cref="EvaluatePolicyQuery"/>.</summary>
public sealed class EvaluatePolicyQueryHandler(GovernanceReader reader) : IQueryHandler<EvaluatePolicyQuery, PolicyVerdict>
{
    public async ValueTask<PolicyVerdict> Handle(EvaluatePolicyQuery q, CancellationToken ct)
    {
        var (policy, _) = await reader.ReadAsync(q.WorkspaceId, ct);
        var args = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(q.ArgumentsJson))
        {
            using var doc = JsonDocument.Parse(q.ArgumentsJson);
            foreach (var p in doc.RootElement.EnumerateObject()) args[p.Name] = p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() ?? "" : p.Value.GetRawText();
        }
        return PolicyEngine.Evaluate(policy, new PolicyInput(q.Tool, q.SideEffect, q.Agent, args));
    }
}
