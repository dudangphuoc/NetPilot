using Copilot.Cqrs;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Public;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed partial class TasksAccessGrpcService
{
    public override async Task<V1.ListPublicHiddenFieldsResponse> ListPublicHiddenFields(V1.ListPublicHiddenFieldsRequest r, ServerCallContext context)
    {
        var response = new V1.ListPublicHiddenFieldsResponse();
        response.FieldIds.AddRange((await mediator.Query(new ListPublicHiddenFieldsQuery(Project(r.ProjectId)), context.CancellationToken)).Select(id => id.ToString()));
        return response;
    }

    public override async Task<V1.SetFieldPublicHiddenResponse> SetFieldPublicHidden(V1.SetFieldPublicHiddenRequest r, ServerCallContext context)
    {
        var ids = await mediator.Send(new SetFieldPublicHiddenCommand(Project(r.ProjectId), ProtoIds.Parse(r.FieldId, "field_id"), r.Hidden), context.CancellationToken);
        var response = new V1.SetFieldPublicHiddenResponse();
        response.FieldIds.AddRange(ids.Select(id => id.ToString()));
        return response;
    }

    public override async Task<V1.GetProjectJoinCodeResponse> GetProjectJoinCode(V1.GetProjectJoinCodeRequest r, ServerCallContext context) =>
        new() { JoinCode = await mediator.Query(new GetProjectJoinCodeQuery(Project(r.ProjectId)), context.CancellationToken) };
}
