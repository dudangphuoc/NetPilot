using Copilot.Modules.Tasks.Handover;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed partial class TasksAccessGrpcService
{
    public override async Task<V1.HandoverUserWorkResponse> HandoverUserWork(V1.HandoverUserWorkRequest r, ServerCallContext context)
    {
        var result = await mediator.Send(new HandoverUserWorkCommand(ProtoIds.Parse(r.FromUserId, "from_user_id"), ProtoIds.Parse(r.ToUserId, "to_user_id"),
            [.. r.ProjectIds.Select(Project)], r.MoveItems, r.MoveOwner), context.CancellationToken);
        var response = new V1.HandoverUserWorkResponse { ItemsMoved = result.ItemsMoved };
        response.DoneProjectIds.AddRange(result.Done.Select(id => id.ToString()));
        response.SkippedProjectIds.AddRange(result.Skipped.Select(id => id.ToString()));
        return response;
    }

    public override async Task<V1.ListOrphanedWorkResponse> ListOrphanedWork(V1.ListOrphanedWorkRequest r, ServerCallContext context)
    {
        var response = new V1.ListOrphanedWorkResponse();
        response.Work.AddRange((await mediator.Query(new ListOrphanedWorkQuery([.. r.ProjectIds.Select(Project)]), context.CancellationToken)).Select(w => new V1.OrphanedWork
        {
            ProjectId = w.Row.ProjectId.ToString(), ProjectKey = w.Row.ProjectKey, Kind = w.Row.Kind, RefId = w.Row.RefId.ToString(), Title = w.Row.Title,
            UserId = w.Row.UserId.ToString(), UserName = w.UserName,
        }));
        return response;
    }

    public override async Task<V1.ListOffboardedPeopleResponse> ListOffboardedPeople(V1.ListOffboardedPeopleRequest r, ServerCallContext context)
    {
        var response = new V1.ListOffboardedPeopleResponse();
        response.People.AddRange((await mediator.Query(new ListOffboardedPeopleQuery(), context.CancellationToken))
            .Select(p => new V1.OffboardedPerson { UserId = p.Id.ToString(), Name = p.Name }));
        return response;
    }
}
