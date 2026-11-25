using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Governance.Commands;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

/// <summary>GovernanceService: maps proto messages to governance commands/queries (no logic here).</summary>
public sealed class GovernanceGrpcService(IMediator mediator) : V1.GovernanceService.GovernanceServiceBase
{
    public override async Task<V1.GetGovernanceResponse> GetGovernance(V1.GetGovernanceRequest r, ServerCallContext context)
    {
        var v = await mediator.Query(new GetGovernanceQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id")), context.CancellationToken);
        return new() { PolicyVersion = v.PolicyVersion ?? 0, PolicyYaml = v.Yaml ?? "", WorkspaceKilled = v.WorkspaceKilled, InstanceKilled = v.InstanceKilled };
    }

    public override async Task<V1.SetPolicyResponse> SetPolicy(V1.SetPolicyRequest r, ServerCallContext context) =>
        new() { Version = await mediator.Send(new SetPolicyCommand(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Yaml), context.CancellationToken) };

    public override async Task<V1.EvaluatePolicyResponse> EvaluatePolicy(V1.EvaluatePolicyRequest r, ServerCallContext context)
    {
        var v = await mediator.Query(new EvaluatePolicyQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Tool, r.SideEffect, r.Agent, r.ArgumentsJson), context.CancellationToken);
        var response = new V1.EvaluatePolicyResponse { Action = SqlMapping.EnumToDb(v.Action), Rule = v.Rule };
        response.Approvers.AddRange(v.Approvers);
        return response;
    }

    public override async Task<V1.SetKillSwitchResponse> SetKillSwitch(V1.SetKillSwitchRequest r, ServerCallContext context)
    {
        await mediator.Send(new SetKillSwitchCommand(ProtoIds.ParseOptional(r.WorkspaceId, "workspace_id"), r.Active, r.Reason), context.CancellationToken);
        return new();
    }

    public override async Task<V1.ListAuditResponse> ListAudit(V1.ListAuditRequest r, ServerCallContext context)
    {
        var rows = await mediator.Query(new ListAuditQuery(ProtoIds.Parse(r.WorkspaceId, "workspace_id"), r.Limit > 0 ? r.Limit : 100), context.CancellationToken);
        var response = new V1.ListAuditResponse();
        response.Entries.AddRange(rows.Select(a => new V1.AuditEntry
        {
            Id = a.Id.ToString(), At = Timestamp.FromDateTimeOffset(a.At), Actor = a.Actor?.ToString() ?? "", Action = a.Action, Target = a.Target, DetailJson = a.Detail,
        }));
        return response;
    }
}
