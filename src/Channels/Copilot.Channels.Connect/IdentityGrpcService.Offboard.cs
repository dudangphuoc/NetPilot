using Copilot.Contracts.V1;
using Copilot.Modules.Identity.Users;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;

namespace Copilot.Channels.Connect;

public sealed partial class IdentityGrpcService
{
    private const int DefaultInactiveDays = 30;

    public override async Task<OffboardUserResponse> OffboardUser(OffboardUserRequest r, ServerCallContext context)
    {
        var perProject = new Dictionary<Guid, Guid>();
        foreach (var target in r.PerProject)
            perProject[ProtoIds.Parse(target.ProjectId, "per_project.project_id")] = ProtoIds.Parse(target.ToUserId, "per_project.to_user_id");
        await mediator.Send(new OffboardUserCommand(ProtoIds.Parse(r.UserId, "user_id"), ProtoIds.ParseOptional(r.DefaultToUserId, "default_to_user_id"), perProject),
            context.CancellationToken);
        return new OffboardUserResponse();
    }

    public override async Task<ListInactiveUsersResponse> ListInactiveUsers(ListInactiveUsersRequest r, ServerCallContext context)
    {
        var days = r.Days > 0 ? r.Days : DefaultInactiveDays;
        var response = new ListInactiveUsersResponse();
        response.Users.AddRange((await mediator.Query(new ListInactiveUsersQuery(days), context.CancellationToken)).Select(u => new InactiveUser
        {
            UserId = u.Id.ToString(), Email = u.Email, Name = u.Name, LastSeenAt = u.LastSeenAt is { } seen ? Timestamp.FromDateTimeOffset(seen) : null,
            CreatedAt = Timestamp.FromDateTimeOffset(u.CreatedAt), InactiveDays = u.InactiveDays,
        }));
        return response;
    }

    public override async Task<ListOwnedProjectsResponse> ListOwnedProjects(ListOwnedProjectsRequest r, ServerCallContext context)
    {
        var response = new ListOwnedProjectsResponse();
        response.Projects.AddRange((await mediator.Query(new ListOwnedProjectsQuery(ProtoIds.Parse(r.UserId, "user_id")), context.CancellationToken))
            .Select(p => new OwnedProject { ProjectId = p.ProjectId.ToString(), Key = p.Key }));
        return response;
    }
}
