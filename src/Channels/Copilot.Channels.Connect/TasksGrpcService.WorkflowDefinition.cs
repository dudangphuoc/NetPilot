using Copilot.Modules.Tasks.Fields;
using Copilot.Modules.Tasks.Workflows;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed partial class TasksGrpcService
{
    public override async Task<V1.GetProjectWorkflowDefinitionResponse> GetProjectWorkflowDefinition(V1.GetProjectWorkflowDefinitionRequest r,
        ServerCallContext context) =>
        new() { Definition = Definition(await mediator.Query(new GetProjectWorkflowDefinitionQuery(Project(r.ProjectId)), context.CancellationToken)) };

    public override async Task<V1.SaveProjectWorkflowDefinitionResponse> SaveProjectWorkflowDefinition(V1.SaveProjectWorkflowDefinitionRequest r,
        ServerCallContext context) => new()
    {
        Definition = Definition(await mediator.Send(new SaveProjectWorkflowDefinitionCommand(Project(r.ProjectId),
            [.. r.Statuses.Select(o => new FieldOptionInput(ProtoIds.ParseOptional(o.Id, "statuses.id"), o.Name, o.Color, o.Category))],
            [.. r.Transitions.Select(t => new WorkflowLink(t.FromIndex, t.ToIndex))],
            [.. r.Rules.Select(x => new WorkflowRule(x.Trigger, x.ToIndex))],
            [.. r.Moves.Select(m => new WorkflowStatusMove(ProtoIds.Parse(m.RemovedId, "moves.removed_id"), m.ToIndex))]), context.CancellationToken)),
    };

    private static V1.ProjectWorkflowDefinition Definition(WorkflowDefinition d) => new()
    {
        StatusFieldId = d.StatusFieldId?.ToString() ?? "",
        Statuses = { d.Statuses.Select(o => new V1.ProjectFieldOption { Id = o.Id.ToString(), Name = o.Name, Color = o.Color, Category = o.Category ?? "", Position = o.Position }) },
        ItemCounts = { d.ItemCounts },
        Transitions = { d.Transitions.Select(t => new V1.WorkflowTransition { FromIndex = t.From, ToIndex = t.To }) },
        Rules = { d.Rules.Select(x => new V1.WorkflowRule { Trigger = x.Trigger, ToIndex = x.To }) },
    };
}
